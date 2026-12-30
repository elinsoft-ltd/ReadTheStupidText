### Slice 771 — Dino on Sonos: every book plays with Dino Plus, and each starts and ends with its name
**Product:** Dino

*In progress (2026-12-30): part A done; part B merged as PR #2796 (5e4e13367); part E done, PRs #2795 (0df5a0ec9) and #2807 (336e4467d); part C merged as PR #2801 (939845633), not released yet; part D: D1 and D2 done, D3's texts and clips done (branch `feat/s771d`, not merged); D3's page words, D4 and D5 open, waiting for the release that holds part C.*

**Untried:** what the Sonos app does when a link that worked is refused as expired (does "Reauthorize" open Dino's Connect page and finish), and how the store read at Connect behaves on a phone with a running subscription

**Analytics:** `screen` `sonos_link:shown`, `tap` `sonos_link:connect` and the existing endings stay (who opens, presses, finishes); new: Plus offered and Plus taken on the Connect page, each refused Connect with its reason (no plan, ended, store not reached, other), reconnect asked (a link reached 3 months) and reconnect done, and each refused play on Sonos with its reason (no proof, ended, 3 months passed, store not reached); `book_listened` with platform `sonos` already counts the books played. Every new value goes in `docs/analytics/events.md` and the Worker's allow list, live before the app release.

**Touches:** `worker/sonos-link.ts` (over 20 lines), `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/ListenTrack.cs` (over 20 lines); each part below has its own full line

## Why

Owner, 2026-12-30, after trying Dino on his Sonos in the evening of 2026-12-29:

- "the authorize worked, but it still showed an error"
- "it as not starting and ending with the books name, like waht I do in the app"
- "it was not playing the paid content even though there should be no difference between the books on sonos, they should always have a plus account to be able to use it"
- "my phone had a subscription at a time, but sonos still was playing buy subscriont from dino to play this content"

## What is known (read 2026-12-30)

- **The error after Connect is Slice 766's**, fixed in dino-v1.150.16 (published 2026-12-29 19:37 UTC). `dino_usage` shows `confirm_ok` from Android 1.150.9 in the 16:00 UTC hour, and D1 shows links made at 16:21 and 16:22 UTC; that these are the owner's evening try is inferred. The S21's add on 1.150.16 at 2026-12-30 00:06 UTC ended with "Setup complete". Nothing to build for it here.
- **None of the 11 rows in D1 `sonos_homes` holds a subscription proof.** So the Worker answers every paid book with the subscribe message, whatever the phone's plan is. Whether the owner's plan was running at that moment is not known.
- **Likely cause, not proven:** `SonosLinkPage.SubscriptionProofAsync` calls `BookPurchases.RefreshLastListedAsync`, an `interactive: true` read. Such a read may end once the prices are in, before the store has said what the account owns (Slice 754), so the proof can still be null. The page then links without one and says nothing. The later attach by claim (Slice 466) has left no proof on any row either.
- A link without a proof is counted as an ordinary `confirm_ok`, and a play that gets the subscribe message is not counted at all.
- The Sonos track is the story's sentences only (`ListenTrackPlan`). The app adds the title and "And that was the story of ..." from the pack's own `spoken` clips (Slice 485). Alexa plays the same track files.

## Decisions (owner, 2026-12-30; Decision 180)

1. **Sonos needs Dino Plus, for every book, the free ones too.** This replaces the "free books on a linked home" part of Decision 175 for Sonos. A free trial counts, a single bought book does not (suggested by this session, owner: "agreed").
2. Connect asks the store first. With Plus it links. Without Plus it offers Plus and does not link.
3. If Plus ends later, the books stay visible and Sonos says Plus is needed ("agreed").
4. **"it should also show how long is remaming from the plan and should re-authorize every 3 months".**
5. Every book starts with its name and ends with the ending line, in all languages, from the app's own narrator clips; a family member's own recording stays in the app ("yes").
6. The counts on the Analytics line ("agreed").

Decided by this session, shown in the plan the owner answered with "ship it":

- The 3 months run from the last Connect, for monthly and yearly plans alike, and the Worker enforces them.
- Links with no proof must Connect again once.
- Alexa's free and paid rules do not change; only its sound files do.
- Windows has no store proof for Sonos, so its Connect page sends the grown-up to the phone.
- The rule is switched on (part D) only after a release with part C is out, so nobody meets a refusal their app cannot explain.

Decided by this session, not in that plan: a grace period counts as Plus, and with the paid-books switch off everything stays free (both as today).

## Work

**A. Find why no proof arrives, and what Sonos does with an expired link**
**Touches, part A:** `docs/plan/slices/771-dino-sonos-needs-dino-plus.md` (over 20 lines)
**Waits for:** none

- [x] **A1.** Probe on the S21 with the released app and a running test subscription: Connect from the real Sonos app, with logcat (`[SonosLink]`, the store read's lines) and the D1 row of the same minute. Show whether the proof was null, refused or lost, and at which step; then whether the later attach by claim ran and what it was answered. Write the cause here.
  - **Result (S21, dino 1.150.16, 2026-12-30 01:10 to 01:21 UTC; evidence `reviews/s771-a1/` in the worktrees folder):** the missing proof was not reproduced. With a running test plan, app already open, Connect stored the proof (row made 01:17:33 `has_proof=1`; the store had answered `Active` two seconds before the page closed).
  - The link of 00:06:33 had no proof because the plan had ended (`subscription Expired`), and the page linked without a word. It got its proof at 01:15 by the claim, as soon as a plan ran, so the later attach works.
  - The two links of 29 December (16:21, 16:22 UTC) still have no proof. No log says why; an ended test plan is likely, not proven. A cold start straight into Connect was not tried, so C1 still waits for what the account owns before it links.
  - Release builds write no `[SonosLink]` line, so the outcome was read from the `[Purchases]` lines and D1.
- [x] **A2.** Probe: let one linked test home get the "expired" answer, and record what the Sonos app shows, whether its Reauthorize button calls `getAppLink` and opens Dino's Connect page, and whether browsing works after it. Write the result here; it decides how the 3-month reconnect is asked.
  - **Result: not seen on the device.** No ordinary action made the Sonos app show its reconnect screen, so this rests on docs.sonos.com, read 2026-12-30 (*Error handling*, *Use authentication tokens*, *getUserInfo*):
  - `Client.AuthTokenExpired` shows Sonos's "reauthorization wizard" and sends the person through the authorization process again. The Worker already answers it for a login it does not know. B2 uses it for the 3 months.
  - `Client.TokenRefreshRequired` shows nothing, so it is not used for this.
  - Not in the docs: whether `getAppLink` is called again on that tap, whether the account is updated or added a second time, and what happens to a play already running. Our `userIdHashCode` stays the same after a relink. D5 proves these on the real Sonos with a shortened limit, before the rule goes on for everybody.
  - `getUserInfo` documents only an id and a nickname, and the `getMetadata` page names no text-only row, so D2 has no documented place for the time left.

**B. Worker: the plan's end, the 3-month limit and the reasons, not yet enforced**

*Built (2026-12-30), merged as PR #2796 (5e4e13367).*
**Touches, part B:** `worker/sonos-link.ts` (over 20 lines), `worker/sonos/media.ts` (over 20 lines), `worker/sonos/smapi.ts` (over 20 lines), `worker/sonos/gate.ts` (under 20 lines), `worker/sonos.ts` (under 20 lines), `worker/index.ts` (under 20 lines), `worker/sonos-fault-usage.ts` (over 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/schema/sonos-homes.sql` (under 20 lines), `wrangler.jsonc` (under 20 lines), `wrangler.workers-dev.jsonc` (under 20 lines), `worker/sonos-link.test.mjs` (over 20 lines), `worker/sonos.test.mjs` (over 20 lines), `worker/sonos-fault-usage.test.mjs` (over 20 lines), `worker/events-ui.test.mjs` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `docs/DEPLOYING.md` (under 20 lines)
**Waits for:** A (its cause and the expired-link answer decide the calls)

- [x] **B1.** One switch, off by default, read from the Worker's config: "Sonos needs Plus". Off: today's behaviour exactly.
- [x] **B2.** With it on: a Connect with no proof is refused with its own reason; a home without an active plan plays nothing (free books go through the media route too) and hears the "Plus is needed" message; a home linked more than 3 calendar months ago is refused with the answer A2 proved, on browse, play and token refresh. A play already running is never cut. A store that cannot be asked is never told as "no Plus".
  - Details (read in the code, 2026-12-30): the 3 months count from `created_at`, which a relink keeps today (`sonos-link.ts`, the comment above the home insert), so a Connect by the app now sets it to the time of that Connect; no new column and no hand-run database step. A renew or a claim attach does not move it. A home over the limit gets `Client.AuthTokenExpired` on browse, `getMediaURI` and token refresh, and 401 on the first request of a play on the media route; a `Range` or `HEAD` continuation goes on. Its row and tokens stay, so the next Connect replaces them. The limit is a setting beside the switch, so D5 can shorten it. With the paid-books switch off nothing is refused.
- [x] **B3.** The Connect answer carries the plan's end date and the next reconnect date, whether the switch is on or off.
- [x] **B4.** Count each refusal with its reason, reconnect asked and reconnect done, each with a test that it fires with its fields.
  - **Built (2026-12-30):** vars `SONOS_NEEDS_PLUS` (`"false"`) and `SONOS_RELINK_MONTHS` (`"3"`) in both wrangler files, read by `sonosRuleOf` in `index.ts`; `Home.linkedAt` is the row's `created_at`, now set again by every Connect (a renew and a claim attach leave it). Connect answer: `nextReconnectAt` always, `planEndsAt` only when the store gave one. Refused Connect with no Plus: 403 `plus_needed`, nothing stored. Counts (`sonos_link` detail): `refused:confirm:no_plan`, `refused:token:three_months`, `refused:browse:three_months`, `refused:play:{no_proof,ended,three_months,store_not_reached}`, `reconnect_asked`, `reconnect_done`; play counts and the over-limit answers only with the rule on. Review notes (small, not fixed): `store_not_reached` is also counted on Range/HEAD continuations; a first play request that carries a Range header skips the 401 (unverified on a real speaker, D5); `reconnect_asked` counts per refused call and `reconnect_done` also fires with the paid-books switch off; `nextReconnectAt` counts from confirm time while `created_at` is set at token issue. Open for D4: a home relinked before this change keeps its first `created_at`, so it is asked to reconnect once when the rule goes on. Part D's shelf and word changes are not built here (a free book of a home without a plan already plays the subscribe message; the Free shelf still shows).

**C. App, Android and iPhone: Plus first, time left, next reconnect**

*Built (2026-12-30), merged as PR #2801 (939845633); not released yet.*
**Touches, part C:** `src/Dino/DinoReader.App/SonosLinkPage.xaml` (over 20 lines), `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/SonosProofRenewal.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/SonosLinkedProof.cs` (under 20 lines), `src/Dino/DinoReader.Core/SonosLink.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/SonosPlus*.resx` (new) (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.SonosPlus.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.Sonos.cs` (over 20 lines), `.maestro/dino/sonos-link-screen.yaml` (over 20 lines), `.maestro/dino/ios-sonos-gate.yaml` (under 20 lines), `tests/Dino/DinoReader.Tests/SonosLinkTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/SonosLinkWiringTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/SonosProofRenewalTests.cs` (over 20 lines), `docs/analytics/events.md` (under 20 lines), `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events-ui.test.mjs` (under 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/StorePage.Plans.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx` (3 lines), `.claude/test-map.json` (generated) (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.Purchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/PurchasesHookPlan.cs` (over 20 lines), `src/Dino/DinoReader.App/LanguageCard.cs` (under 20 lines), `.maestro/dino/sonos-link-farsi.yaml` (new) (over 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines)
**Waits for:** A (its cause is fixed here), B (reads the two dates and the reasons it sends)

- [x] **C1.** Fix the cause A1 found: Connect waits for the store's answer about the plan, with the loading state and Cancel, and never links without a proof. Store not reached: say so, with Try again.
- [x] **C2.** No Plus: the page offers Dino Plus (the app's own Plus page) and does not link; after buying, it goes on with the same link. The old "free books only" alert goes.
- [x] **C3.** The page shows how long is left, "Dino Plus: 23 days left, until 22 January", and the next reconnect date after linking. "Renews on" only when the store says the plan renews. No date known: no date shown, never a guess.
- [x] **C4.** Android and iPhone behave the same. Windows says to connect from the phone. All app languages, own string set (`Features/SonosPlus`).
- [x] **C5.** The counts of the Analytics line, each with a test that it fires.
  - **Built (2026-12-30, cloud batch s771c-b1):** decisions are pure code in `DinoReader.Core/SonosLink.cs` (`SonosPlus`: the three store answers, step, Worker answer, dates, calendar-day count in the device's zone; tests in `SonosLinkTests`). `BookPurchases.ReadPlanForSonosAsync` is a non-interactive read (waits until the account's plans are known) and replaces `RefreshLastListedAsync` on the page; the old resend without a proof and `SonosLink_FreeOnly` (property and every language's line) are gone. A reached read that answers `Unknown` (iOS: nothing at all) counts as no plan, a read with no answer about the plans as not known. Plus trip: `SonosPlusTrip` keeps code and language, the page pops, the Store tab opens the Plus page (`RequestPlans`), and `StorePage.Plans.cs` watches `_plusOpen`/member sheet and offers the code again when it closes (a 10-minute cap drops a trip nobody comes back from); `Store/StorePage.DinoPlus.cs` is claimed by #2785 so it is not edited. The next reconnect date is kept in Preferences (`dino.sonos.reconnect`). Counts: `sonos_link:` `plus_offered`, `plus_opened`, `plus_taken`, `plus_left`, `store_not_reached`, `plus_refused`, `reconnect_shown` (app, `UiScreenActions`, Worker `SCREEN_ACTIONS`, `docs/analytics/events.md`). Strings: `Features/SonosPlus` (10 keys, 22 languages). Debug: with the pretend store on, `sonos-hand-back` runs the rule against it (`fake-subscription state=active|expired`, `fake-purchases offline=1`); flow cases in `sonos-link-screen.yaml`; the new hooks needed no change to `DinoTestCommands.cs`.
  - **Checked (2026-12-30):** Android emulator on 1446bbf02: `sonos-link-farsi.yaml` and `sonos-link-screen.yaml` pass whole, the Farsi and Arabic pictures were looked at (`reviews/s771c-android-4/`), no crash; the Plus trip with a purchase on 551756485 (`reviews/s771c-android/`). iPhone simulator on 3bce38cb2: `sonos-link-screen.yaml` and `ios-sonos-gate.yaml` pass (run 52675043510); the final version's iPhone run is 52684531820, its result is in PR #2801.
  - **Not yet verified, for D5:** the Plus trip and Connect with a real plan against the real Sonos on the S21, and whether the waiting Sonos activity survives the trip (`WaitingHostOf` finds the same activity; unproven).
  - *Small review findings, not fixed (`s771c-medium-4.md`):* only January of the Farsi month names has a test. (The flow's cleanup and its Arabic month pattern were changed together with its iPhone fix: in run 52684531820 iOS's "Open in Dino?" question came up after the flow's one tap, so the flow now answers it for up to 6 tries.) `helpers/ios-hook.yaml` still taps that question once, so a slow Mac can fail any iPhone flow the same way; for the index pass.
  - **Known:** If Dino Plus cannot open (paid books unknown on the Store page) the grown-up lands on the Store tab and Sonos's link code is not offered again.

  Details for part C (decided by this session, 2026-12-30, from part A's result and part B as built):
  - **Three store answers, kept apart:** a running plan (send its proof), no plan, and not known yet or not reached. Only the second offers Plus. A read that ended with prices but before ownership counts as not known: the wait goes on, then "Try again". A link is never sent without a proof, except while the paid-books switch is off (then everything is free, as today).
  - **The Worker's answers:** 403 `plus_needed` shows the Plus offer; 429 and 503 show "Try again"; the old resend without a proof (`PostAsync`) goes, and `SonosLink_FreeOnly` with it. The page works the same with the Worker's switch off or on.
  - **After buying Plus** the page comes back with the same link code, story language and waiting Sonos activity, reads the store again and connects on the next press; an expired code says so as today. Leaving the Plus page without buying returns to the Connect page, still usable.
  - **Dates:** time left is shown as soon as the store read gave an end. The page also says that Sonos asks to connect again every 3 months. The exact next date (`nextReconnectAt`) comes with the Connect answer, and the page then closes at once to return to Sonos, so it is remembered on the device and shown the next time the page opens. No extra press before Sonos is reopened. Dates and day counts follow the app language; the last day says "ends today", never "0 days left".
  - Test plans last minutes, so a plan that ends today must read well too.
  - **Changed after the device run and the second check pass (decided by this session, 2026-12-30):** the page never says "renews on". The app holds no auto-renew flag (`SubscriptionCard.StateLineOf` goes by the product alone), so it cannot tell a cancelled plan from a renewing one. The last day reads "Your current Dino Plus period ends today", true for both, on Android and iPhone.
  - **Farsi and Arabic (device pictures, 2026-12-30):** a text that starts with "Sonos" or "Dino Plus" was laid out left to right, so its words came out in the wrong order. Every text of the page now takes its direction from the app language and goes through the language card's isolate; the layout still never mirrors. The date and the day count follow the app language: month names and digits are the language's own, and the calendar is the Gregorian one on every platform (decided by this session: .NET gave the Persian calendar on the PC and the Gregorian one on Android; Google, Apple and the store card use Gregorian dates). A number never follows a Latin name directly in a Farsi or Arabic text, because Persian digits then join the name's left-to-right run; a test guards it.
  - **Found, not this slice's work:** the title of the "Close Dino?" question has the same wrong order in Farsi, because it starts with the app's name (`AppResources.fa.resx:24`; picture `reviews/s771c-android-3/fa-other-page.png`). It goes to *Outstanding work* in the index pass.
  - **Rule, lifted 2026-12-30** (`src/Dino/DinoReader.App/CLAUDE.md`, "Layout never mirrors"): an app text that can start with a Latin name takes RightToLeft from the app language and an isolate, never from its own first letter.
  - Findings of `s771c-medium-3.md`, both small: the Korean date has its test now; the direction rule is lifted in the index pass (above).

third review: the third device run (pictures of cf40d1878, 04:38Z to 04:50Z 2026-12-30) found the Farsi number order and the calendar difference, so the date code and the Farsi words changed after `s771c-medium-3.md`; the check covers only that change.

  - **Found, not this slice's work:** the store's own member card says "renews on <date>" for the same reason to someone who cancelled on an iPhone; fixing it needs StoreKit's auto-renew state. It goes to *Outstanding work* in the index pass.

**D. Sonos itself: the rule on, no free or locked books, the time left, the words**

*In progress (2026-12-30): D1 and D2 done, D3's texts and clips done; D3's page words, D4 and D5 open.*
**Touches, part D:** `wrangler.jsonc` (under 20 lines), `wrangler.workers-dev.jsonc` (under 20 lines), `worker/sonos/views.ts` (over 20 lines), `worker/sonos-shelves.ts` (over 20 lines), `worker/sonos-labels.ts` (over 20 lines), `worker/sonos-shelves.test.mjs` (over 20 lines), `worker/sonos.test.mjs` (over 20 lines), `tools/dino/sonos-subscribe/subscribe_clips.py` (under 20 lines), `tools/dino/sonos-subscribe/test_subscribe_clips.py` (under 20 lines), `PRIVACY.md` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `site/dino/sonos-link.html` (under 20 lines), `worker/sonos-soap.ts` (under 20 lines), `worker/sonos-link.test.mjs` (under 20 lines), `worker/sonos-search.test.mjs` (under 20 lines)
**Waits for:** B (switches its rule on), C (a released app must be able to explain the refusal)

- [x] **D1.** The Free shelf and the "In the Dino app" labels go on Sonos; every book is listed the same way. Old ids of the Free shelf still answer (a favourite made earlier).
  - **Built (cloud batch s771d-b1, 2026-12-30):** the shelf list is Bedtime, New, ages, A-Z; a book line is "Ages 3–5 · 6 min" for every book (`freeTag`, `paidTag`, `free` and `accessWord` are gone from all 22 label sets). `Shelf.Free` stays only as an id: `lang:<code>/free` and `lang:<story>-<label>/free` still parse, browse (every book of the language, like A-Z), queue under Play (the playable ones), answer `getExtendedMetadata` with the All title in the phone's language and keep their `free.png` picture (`folderOfId` builds that one row itself, since no list holds it). Tests: `sonos.test.mjs` (old id in both forms, list has no `free`, book lines carry no access word), `sonos-shelves.test.mjs`, `sonos-art.test.mjs` unchanged and green. `docs/design/sonos/README.md` holds no line about the Free shelf or the access words, so it is not edited. The catalog token changes by itself (shelf list and book lines are part of it). No new analytics event: nothing new can be tapped or chosen.
- [x] **D2.** Show the time left inside Dino on Sonos if a row or subtitle can carry it (Sonos docs first); if it cannot, write here why, and the app's page is the one place.
  - **Result: nothing built; the app's Connect page is the one place.** (1) Sonos documents no field for it: `getUserInfo` returns an id and a nickname only, and the `getMetadata` page names no text-only row (read in part A, 2026-12-30: https://docs.sonos.com/docs/getuserinfo, https://docs.sonos.com/docs/getmetadata, https://docs.sonos.com/docs/error-handling). This batch could not read docs.sonos.com again (the cloud session's network refuses that host), so (1) rests on part A's read. (2) Our own rows could carry text (the linked root's Story language row has a subtitle), but the Worker does not hold the plan's end: `sonos_homes` keeps the sealed proof, and the end date only comes from a store call at Connect (`expiresAt` in `checkProofDetail`, sent once in the Connect answer). A browse that showed it would ask the store on every browse, which is slow and rate-limited, or store a date that the next silent renewal makes wrong. (3) Sonos caches browse rows, so the number would be stale the day after it was written, and a wrong day count (or "ends today" shown after a renewal) is worse than none. (4) Time left is a count that changes every day; a row that cannot change every day cannot show it truthfully. The Connect page already shows it, from the store read on the phone, when the grown-up looks.
- [ ] **D3.** The spoken message says Dino Plus is needed, in all 22 languages, rendered and uploaded; the site's link page and the privacy text name the Plus rule, the dates kept and the 3 months.
  - **Open only for the page words:** the privacy and link page words go with D4's pull request, so the box stays unticked.
  - **Texts done (cloud batch s771d-b1, 2026-12-30):** `SUBSCRIBE_MESSAGES` in `worker/sonos-labels.ts` is rewritten in all 22 languages: "You need Dino Plus to hear this story on Sonos. You can get Dino Plus in the Dino app." (no "subscribe" as the main word; true for a home that never had Plus and one whose Plus ended, for a free and a paid book). Names follow the app's own `SonosPlus*.resx` wording; Farsi and Arabic write the names for a speech voice (داینو پلاس, سونوس; داينو بلس). `subscribe_clips.py` docstring and flag text say 22 and the new words; its test checks the English text, that every language names Dino Plus twice and that Farsi says it. **Decision: `PRIVACY.md`, `site/dino/privacy.html` and `site/dino/sonos-link.html` are not edited in this part:** their words about the Plus rule, the dates kept and the 3 months are true only once the rule is on, so they go with D4's pull request (with `src/pages/dino/privacy.astro` in `elinsoft-ltd/elinsoft-site`, as `worker/CLAUDE.md` asks). `SONOS_NEEDS_PLUS` stays `"false"` and `SONOS_RELINK_MONTHS` stays `"3"` in both wrangler files.
  - **Clips rendered and uploaded by the PC (2026-12-30):** `subscribe_clips.py render` made all 22 (6.6 to 10.3 s each, mean volume -18.0 to -22.5 dB, so none is silent; Gemini's limit of 10 requests a minute stopped the first run after 11, and the rerun kept those and made the rest). `upload` put all 22 in R2. Read back: `https://dinoreader.sirous.uk/sonos/subscribe/<lang>.m4a` answers 200 `audio/mp4` for all 22, and every file is byte-identical to the rendered one. Before this, 15 languages had the old "subscribe" clip, and `hi it ko pl ro tr uk` answered 404.
  - **Open, for D5:** nobody has listened to the new clips. Volume, length and bytes were measured; the spoken words were not checked by ear. Hear the message in English and Farsi on the real Sonos (the owner reviews only those two).
- [ ] **D4.** After the release with part C is out, switch the rule on through a pull request, and read the live answer.
- [ ] **D5.** On the S21 and the real Sonos: Connect with Plus, a paid and a free book play from name to ending; without Plus nothing plays and Connect offers Plus; a shortened test limit makes a home ask for the reconnect, and it works again after it. This is Slice 766's *Repeatable check* plus these cases.

resume: (part D, 2026-12-30) The newest releases, dino-v1.150.16 to .18, do not hold part C (939845633), so the rule may not be switched on yet. When a Dino release holding part C is out:
1. D4's pull request sets `SONOS_NEEDS_PLUS` to `"true"` in `wrangler.jsonc` and `wrangler.workers-dev.jsonc` (never a test value for `SONOS_RELINK_MONTHS`).
2. The same pull request changes `PRIVACY.md` (its date line and the Sonos paragraphs near lines 237 and 335), `site/dino/privacy.html` (date near line 30, text near lines 146-168 and 240) and `site/dino/sonos-link.html`, plus `src/pages/dino/privacy.astro` in `elinsoft-ltd/elinsoft-site`.
3. It must merge without the skip marker, or be followed by a Workers Builds run of `main`, or the Worker does not change. Then read the live answer.
4. Then D5.

Part D's own Worker change (D1, the not-playable text) is not live from a merge that carries the skip marker; it goes live with the next Workers Builds run of `main`.

**E. Sound files: the name at the start, the ending at the end**

*Built and live (2026-12-30): E1 to E3 merged as PR #2795 (0df5a0ec9), E4 merged as PR #2807 (336e4467d); not yet heard on a real Sonos. E1 and E3 were built in cloud batch 1: the clips' title and ending join the track; `listenTake` runs through the record, meta, Worker and publish script.*

*Small review findings, not fixed:* a request with only `v` keeps the long cache although its bytes change per take; a stale `t` is a 404 for up to 60 s after a new take (Sonos catalogue cache); `ListenTrack.TryBuildOne` removes the older take before the record is saved; the Worker route comment still names only `listen-<lang>-v<n>.m4a` (in *Outstanding work*; `.github/CLAUDE.md` and `tools/dino/premade-audio/README.md` were corrected in the index pass of 2026-12-30); `withBucketListen`'s comment and test miss the take merge and three edge cases.
**Touches, part E:** `tools/dino/DinoReader.BookBuilder/ListenTrack.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/ListenTrackPlan.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/ListenTrackFiles.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ListenTrackTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ListenTrackFilesTests.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/AudioPacks.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/StoreBuilder.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/AudioPackTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreContractTests.cs` (under 20 lines), `tests/contracts/store/listing.json` (under 20 lines), `tests/contracts/store/meta.json` (under 20 lines), `worker/stories.ts` (over 20 lines), `worker/stories-listen.test.mjs` (over 20 lines), `worker/stories-contract.test.mjs` (under 20 lines), `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `.github/scripts/hide-book-text.mjs` (under 20 lines), `.github/scripts/hide-book-text.test.mjs` (under 20 lines), `.github/scripts/check-audio-record.mjs` (under 20 lines), `.github/scripts/check-audio-record.test.mjs` (under 20 lines)
**Waits for:** none

- [x] **E1.** The track plan puts the pack's title clip first and its ending clip last, with the page gap between them and the story. A pack with no such clip fails the build by name, never a silent gap.
- [x] **E2.** List which of the store's books and languages have no title or ending clip. Read 2026-12-30: none; all 23 live books have both clips in all 22 languages (each pack's `manifest.json` `spoken` at the `content.lock` pin, against the live `/api/stories`). Nothing to render.
- [x] **E3.** A rebuilt track gets a new address although the clips' version did not change, so no cache serves the old one, and the app's packs are not downloaded again for it. Design (decided by this session, from the premise check of 2026-12-30): an optional `listenTake` in the audio record and the store's meta; file `listen-<lang>-v<n>-t<k>.m4a`; `listenUrl` `?v=<n>&t=<k>`; no take means today's name and address; a new pack version resets the take. The publish script uploads a track whose take is new (today it never uploads a listed track again) and takes its length. The take does not go into Alexa's token: a saved place then starts a few seconds early, where a new token would restart the book.
- [x] **E4.** *(Done 2026-12-30: PR #2807, publishing run 52671770703 ended with success. Read live at 04:23Z: 23 books, all 506 addresses carry take 1 and all 506 lengths equal the records; the English, Farsi and Japanese tracks of the four free books, 12 whole files, are byte for byte the checked ones. The title and ending were matched by waveform on all 550 built tracks, before publishing. Not yet heard on a real Sonos.)* After the Worker with E3 is live: rebuild every track, with the book list read at run time (23 books in 22 languages on 2026-12-30), book by book with `build-listen` (not `build-listen-all --force`, which also writes the pack zips), about 80 minutes one at a time; push them to the content store and publish; read back the live address and length for each, and check by script that the first and last seconds of three of them are the title and the ending.

**Verification:** `node .github/scripts/test-map.mjs run` per part; the emulator flow `sonos-link-screen.yaml` for with Plus, without Plus and store not reached; D5 on the real Sonos; the live D1 row holds a proof after a Connect with Plus; `dino_usage` shows each new reason once. The iPhone's Connect against a real Sonos goes to *Not yet verified*.

## Review

Part D (D1, D2, D3's texts):

- `D:/ReadTheStupidText-worktrees/reviews/s771d-high.md`: high, at e5139a715, 1 important (fixed), 6 small.
- `D:/ReadTheStupidText-worktrees/reviews/s771d-medium.md`: medium, check pass on the fix (at 2fa629c79), 0 important, no findings.
- Checks on the PC at d693f85ba: `test-map.mjs run` exit 0, its 3 groups (`worker-node`, `tools-node`, `tools-python`) answered by GitHub jobs: `worker-node` passed in `test-downloads`; the two tools groups were still running in `tool-tests (pwsh)` when read, and the merge waits for them. `python -I -W error -m unittest discover` in `tools/dino/sonos-subscribe`: 20 tests OK. `check-no-new-artifacts` exit 0.
- No device check was run: D1 to D3 have none of their own; the real Sonos check is D5.

*From review:*

- review read: D:/ReadTheStupidText-worktrees/reviews/s771d-high.md findings 7/7 "the Sonos app shows that faultstring"
- review read: D:/ReadTheStupidText-worktrees/reviews/s771d-medium.md findings 0/0 "It names Dino Plus, matches the English"
- Fixed #1 (`D:/ReadTheStupidText-worktrees/reviews/s771d-high.md`; commit 2fa629c79, confirmed by the check pass, no separate fixer report file): `FaultMessage.NotPlayable` in `worker/sonos-soap.ts` now says "You need Dino Plus to hear this story. You can get Dino Plus in the Dino app."
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s771d-high.md`): "On an anonymous browse a paid book is listed like any other but `canPlay` is false, with no access word to say why" - an unlinked home cannot play a paid book with the rule on or off, D1 lists every book alike on purpose, and Connect is where Dino Plus is explained.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s771d-high.md`): "The texts changed but the live clips did not" - done today: the PC rendered and uploaded all 22, see D3.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s771d-high.md`): "An old Free favourite opens titled with the All label but `folderArtUrl(origin, Shelf.Free)` still returns the free tile" - only a favourite made earlier shows it, and it still opens and plays.
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s771d-high.md`): "Stale text after D1: still lists `free` as a shelf and" - the rule line in `worker/CLAUDE.md` is lifted in the index pass; comments change nothing a user meets.
- Skipped #6 (`D:/ReadTheStupidText-worktrees/reviews/s771d-high.md`): "The old-Free branch of `folderOfId` is one line of about 260 characters that rebuilds a shelf view inline" - style only, nothing behaves differently.
- Skipped #7 (`D:/ReadTheStupidText-worktrees/reviews/s771d-high.md`): "still show the Free shelf and" - D1 of this slice removes the shelf and the labels; the mocks are a record of the earlier design.

#### Small review findings (not fixed)

- worker/sonos/views.ts:117 an anonymous browse lists a paid book as not playable with no word saying why (reviews/s771d-high.md #2)
- worker/sonos-labels.ts:98 an old Free favourite shows the Free picture under the All title (reviews/s771d-high.md #4)
- worker/CLAUDE.md:47 and Worker comments still describe the Free shelf, the old paid label or 15 app languages (reviews/s771d-high.md #5)
- worker/sonos/views.ts:304 the old-Free branch of `folderOfId` is one very long line (reviews/s771d-high.md #6)
- docs/design/sonos/Main.dc.html:19 the Sonos mocks still show the Free shelf and access subtitles (reviews/s771d-high.md #7)

#### For CLAUDE.md

- `worker/CLAUDE.md` (line 47): Sonos has no Free shelf and no access word on a book line; old `free` shelf ids still answer and list every book of the language, under the All title (`worker/sonos-shelves.ts`, `folderOfId` in `worker/sonos/views.ts`). Take `free` out of the shelf list and the "In the Dino app" label out of that line. (Slice 771: docs/plan/slices/771-dino-sonos-needs-dino-plus.md)
- `docs/DEPLOYING.md`, the "Slice 439" section, step 2: 15 clips becomes 22, with the new languages (`hi it ko pl ro tr uk`) and the Dino Plus words; also the comments that say "15 app languages". (Slice 771: docs/plan/slices/771-dino-sonos-needs-dino-plus.md)

#### Not yet verified

- [owner] D5: the new spoken message in English and Farsi, heard on the real Sonos (nobody has listened to the new clips).
- [phone] D5: part D's Sonos listing without the Free shelf and access words, on a real Sonos (no device check was run).
