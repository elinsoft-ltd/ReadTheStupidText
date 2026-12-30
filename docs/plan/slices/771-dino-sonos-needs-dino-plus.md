### Slice 771 — Dino on Sonos: every book plays with Dino Plus, and each starts and ends with its name
**Product:** Dino

*Planned.*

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

- [ ] **A1.** Probe on the S21 with the released app and a running test subscription: Connect from the real Sonos app, with logcat (`[SonosLink]`, the store read's lines) and the D1 row of the same minute. Show whether the proof was null, refused or lost, and at which step; then whether the later attach by claim ran and what it was answered. Write the cause here.
- [ ] **A2.** Probe: let one linked test home get the "expired" answer, and record what the Sonos app shows, whether its Reauthorize button calls `getAppLink` and opens Dino's Connect page, and whether browsing works after it. Write the result here; it decides how the 3-month reconnect is asked.

**B. Worker: the plan's end, the 3-month limit and the reasons, not yet enforced**
**Touches, part B:** `worker/sonos-link.ts` (over 20 lines), `worker/sonos/media.ts` (over 20 lines), `worker/sonos/smapi.ts` (over 20 lines), `worker/sonos/gate.ts` (under 20 lines), `worker/sonos.ts` (under 20 lines), `worker/sonos-fault-usage.ts` (over 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/schema/sonos-homes.sql` (under 20 lines), `wrangler.jsonc` (under 20 lines), `wrangler.workers-dev.jsonc` (under 20 lines), `worker/sonos-link.test.mjs` (over 20 lines), `worker/sonos.test.mjs` (over 20 lines), `worker/sonos-fault-usage.test.mjs` (over 20 lines), `worker/events-ui.test.mjs` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `docs/DEPLOYING.md` (under 20 lines)
**Waits for:** A (its cause and the expired-link answer decide the calls)

- [ ] **B1.** One switch, off by default, read from the Worker's config: "Sonos needs Plus". Off: today's behaviour exactly.
- [ ] **B2.** With it on: a Connect with no proof is refused with its own reason; a home without an active plan plays nothing (free books go through the media route too) and hears the "Plus is needed" message; a home linked more than 3 calendar months ago is refused with the answer A2 proved, on browse, play and token refresh. A play already running is never cut. A store that cannot be asked is never told as "no Plus".
- [ ] **B3.** The Connect answer carries the plan's end date and the next reconnect date, whether the switch is on or off.
- [ ] **B4.** Count each refusal with its reason, reconnect asked and reconnect done, each with a test that it fires with its fields.

**C. App, Android and iPhone: Plus first, time left, next reconnect**
**Touches, part C:** `src/Dino/DinoReader.App/SonosLinkPage.xaml` (over 20 lines), `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/SonosProofRenewal.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/SonosLinkedProof.cs` (under 20 lines), `src/Dino/DinoReader.Core/SonosLink.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/SonosPlus*.resx` (new) (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.SonosPlus.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.Sonos.cs` (over 20 lines), `.maestro/dino/sonos-link-screen.yaml` (over 20 lines), `.maestro/dino/ios-sonos-gate.yaml` (under 20 lines), `tests/Dino/DinoReader.Tests/SonosLinkTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/SonosLinkWiringTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/SonosProofRenewalTests.cs` (over 20 lines), `docs/analytics/events.md` (under 20 lines)
**Waits for:** A (its cause is fixed here), B (reads the two dates and the reasons it sends)

- [ ] **C1.** Fix the cause A1 found: Connect waits for the store's answer about the plan, with the loading state and Cancel, and never links without a proof. Store not reached: say so, with Try again.
- [ ] **C2.** No Plus: the page offers Dino Plus (the app's own Plus page) and does not link; after buying, it goes on with the same link. The old "free books only" alert goes.
- [ ] **C3.** The page shows how long is left, "Dino Plus: 23 days left, until 22 January", and the next reconnect date after linking. "Renews on" only when the store says the plan renews. No date known: no date shown, never a guess.
- [ ] **C4.** Android and iPhone behave the same. Windows says to connect from the phone. All app languages, own string set (`Features/SonosPlus`).
- [ ] **C5.** The counts of the Analytics line, each with a test that it fires.

**D. Sonos itself: the rule on, no free or locked books, the time left, the words**
**Touches, part D:** `wrangler.jsonc` (under 20 lines), `wrangler.workers-dev.jsonc` (under 20 lines), `worker/sonos/views.ts` (over 20 lines), `worker/sonos-shelves.ts` (over 20 lines), `worker/sonos-labels.ts` (over 20 lines), `worker/sonos-shelves.test.mjs` (over 20 lines), `worker/sonos.test.mjs` (over 20 lines), `tools/dino/sonos-subscribe/subscribe_clips.py` (under 20 lines), `tools/dino/sonos-subscribe/test_subscribe_clips.py` (under 20 lines), `PRIVACY.md` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `site/dino/sonos-link.html` (under 20 lines)
**Waits for:** B (switches its rule on), C (a released app must be able to explain the refusal)

- [ ] **D1.** The Free shelf and the "In the Dino app" labels go on Sonos; every book is listed the same way. Old ids of the Free shelf still answer (a favourite made earlier).
- [ ] **D2.** Show the time left inside Dino on Sonos if a row or subtitle can carry it (Sonos docs first); if it cannot, write here why, and the app's page is the one place.
- [ ] **D3.** The spoken message says Dino Plus is needed, in all 22 languages, rendered and uploaded; the site's link page and the privacy text name the Plus rule, the dates kept and the 3 months.
- [ ] **D4.** After the release with part C is out, switch the rule on through a pull request, and read the live answer.
- [ ] **D5.** On the S21 and the real Sonos: Connect with Plus, a paid and a free book play from name to ending; without Plus nothing plays and Connect offers Plus; a shortened test limit makes a home ask for the reconnect, and it works again after it. This is Slice 766's *Repeatable check* plus these cases.

**E. Sound files: the name at the start, the ending at the end**

*In progress (2026-12-30), draft PR. E1 and E3 built (cloud batch 1): the clips' title and ending join the track; `listenTake` runs through the record, meta, Worker and publish script. E4 stays open (it rebuilds and publishes the real tracks).*

*Small review findings, not fixed:* a request with only `v` keeps the long cache although its bytes change per take; a stale `t` is a 404 for up to 60 s after a new take (Sonos catalogue cache); `ListenTrack.TryBuildOne` removes the older take before the record is saved; the Worker route comment, `.github/CLAUDE.md` and `tools/dino/premade-audio/README.md` still name only `listen-<lang>-v<n>.m4a`; `withBucketListen`'s comment and test miss the take merge and three edge cases.
**Touches, part E:** `tools/dino/DinoReader.BookBuilder/ListenTrack.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/ListenTrackPlan.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/ListenTrackFiles.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ListenTrackTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ListenTrackFilesTests.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/AudioPacks.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/StoreBuilder.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/AudioPackTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreContractTests.cs` (under 20 lines), `tests/contracts/store/listing.json` (under 20 lines), `tests/contracts/store/meta.json` (under 20 lines), `worker/stories.ts` (over 20 lines), `worker/stories-listen.test.mjs` (over 20 lines), `worker/stories-contract.test.mjs` (under 20 lines), `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `.github/scripts/hide-book-text.mjs` (under 20 lines), `.github/scripts/hide-book-text.test.mjs` (under 20 lines), `.github/scripts/check-audio-record.mjs` (under 20 lines), `.github/scripts/check-audio-record.test.mjs` (under 20 lines)
**Waits for:** none

- [x] **E1.** The track plan puts the pack's title clip first and its ending clip last, with the page gap between them and the story. A pack with no such clip fails the build by name, never a silent gap.
- [x] **E2.** List which of the store's books and languages have no title or ending clip. Read 2026-12-30: none; all 23 live books have both clips in all 22 languages (each pack's `manifest.json` `spoken` at the `content.lock` pin, against the live `/api/stories`). Nothing to render.
- [x] **E3.** A rebuilt track gets a new address although the clips' version did not change, so no cache serves the old one, and the app's packs are not downloaded again for it. Design (decided by this session, from the premise check of 2026-12-30): an optional `listenTake` in the audio record and the store's meta; file `listen-<lang>-v<n>-t<k>.m4a`; `listenUrl` `?v=<n>&t=<k>`; no take means today's name and address; a new pack version resets the take. The publish script uploads a track whose take is new (today it never uploads a listed track again) and takes its length. The take does not go into Alexa's token: a saved place then starts a few seconds early, where a new token would restart the book.
- [ ] **E4.** After the Worker with E3 is live: rebuild every track, with the book list read at run time (23 books in 22 languages on 2026-12-30), book by book with `build-listen` (not `build-listen-all --force`, which also writes the pack zips), about 80 minutes one at a time; push them to the content store and publish; read back the live address and length for each, and check by script that the first and last seconds of three of them are the title and the ending.

**Verification:** `node .github/scripts/test-map.mjs run` per part; the emulator flow `sonos-link-screen.yaml` for with Plus, without Plus and store not reached; D5 on the real Sonos; the live D1 row holds a proof after a Connect with Plus; `dino_usage` shows each new reason once. The iPhone's Connect against a real Sonos goes to *Not yet verified*.
