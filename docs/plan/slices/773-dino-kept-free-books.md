### Slice 773 — Dino: people who already have the free books keep them, and new users get two others
**Product:** Dino

*Planned.*

split-ok: the owner asked on 2026-12-30 to "split the work into slices"; this one must be released before the free list changes, the five others need not wait for that.

**Untried:** none

**Analytics:** `kept_free` detail `shelf`, `download`, `update` or `refused`, with the book, when a kept free book opens on the shelf for the first time in a run, downloads again, updates, or is refused by our server: how many families rely on their old free books, and whether any is locked out. Reused: `store_download`, `book_opened`.

**Touches:** `src/Dino/DinoReader.Core/BookAccess.cs` (over 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `worker/stories.ts` (over 20 lines); each part below has its own full line

## Why

Owner, 2026-12-30:

- "New users get 2 free books. Existing users keep their 4 free books and everything they bought."
- "There are no accounts, so for the books leaving the free list, the phone's own "Free" record counts as owned: they open, get updates and can be downloaded again. Save it in Dino backups. It is lost on a reinstall without a backup."
- "This changes Decision 177 for those books only. Record it as a new decision. The Worker must also allow their downloads, so tell me how it will check that."
- "Ship this before the books become paid, so nobody is locked out."

## What is known (read 2026-12-30)

- The live list has 23 books. Free today: The Gingerbread Man `bee62232085d4c1ab50cdf574530f473`, The Three Little Pigs `966400017c494fb5b045786f53852c9e`, The Lion and the Mouse `1ca50c6936cc44788b992726784e8132`, X Marks the Treasure! `a02c0731b7ac475a896e9184f3575e7b`.
- The new free books, The Little Red Hen `6eff8d779a9542fcafa76ae58ba1e96b` and The Tortoise and the Hare `0fa29ae0d09643a9a16a5e586e8c7119`, are both paid today. **So all 4 books leave the free list, not 2** (told to the owner on 2026-12-30).
- The record is the preference `dino.book.unlocks` (`SubscriptionStore`), one `BookUnlock` per downloaded book. Copies downloaded before Slice 384 may have none.
- `BookAccess.ShelfAccessOf` locks a sold book whose record is `Free` or missing once a store read has completed. `BookUpdater` updates a sold book only when it is owned. The Worker (`paidDenial` in `worker/stories.ts`) asks a store proof for every file of a paid book.
- Backups carry only `readingSpeed` and `animalSounds` as settings (`BackupSettings`).
- While the paid-books switch is off, every download is recorded `Free`. The closed list of 4 ids below keeps that from opening any other book.

## Decisions

Owner, 2026-12-30 (recorded as Decision 181): the quotes above, and the two new free books.

Decided by this session, shown in the plan the owner answered with "plan it":

- The kept books are a closed list of the 4 ids above, in the app and in the Worker. No other book can ever be opened this way.
- A copy of one of the 4 that is on the shelf with no record at all counts as `Free` too (it can only have come from the free time).
- **How the Worker checks:** the app sends `X-Kept-Free: 1` with a file request, only for a book it holds a `Free` record for. The Worker lets it through only for the 4 ids. It cannot prove the claim, since there is no account and no device token. A made-up request could therefore get those 4 books and nothing else.
- The change of the free list itself is a separate step on the owner's go (see *Outstanding work* in `plan.md`), after a release with parts A and B is out and the minimum app version is raised to it. An older app would lock the 4 books.

## Work

**A. The app counts the old free copies as owned**
**Touches, part A:** `src/Dino/DinoReader.Core/BookAccess.cs` (over 20 lines), `src/Dino/DinoReader.Core/SubscriptionAccess.cs` (over 20 lines), `src/Dino/DinoReader.Core/KeptFreeBooks.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/StoryBackupState.cs` (over 20 lines), `src/Dino/DinoReader.Core/StoryBackupWriter.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoryBackupReader.cs` (under 20 lines), `src/Dino/DinoReader.App/BackupPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/BookUpdater.cs` (under 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/SubscriptionStore.cs` (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/KeptFreeBooksTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/BookAccessTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/StoryBackupTests.cs` (over 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** B (the Worker must know the new event and header first)

- [ ] **A1.** `KeptFreeBooks` (Core, pure): the 4 ids and the one rule "kept" = on the list and recorded `Free`, or on the list, on the shelf and without a record. `ShelfAccessOf` then says readable while the book is sold. A record `Subscription` or `FromBefore` does not count.
- [ ] **A2.** A kept book is not offered for sale: its page says "On the shelf", or "Get" when it was removed. It updates (`BookUpdater`) and downloads again, both with `X-Kept-Free: 1`. A real purchase proof goes first when there is one. Removing a kept book from the shelf keeps its record.
- [ ] **A3.** A backup carries the kept ids (only ids on the list, checked on reading as every backup value is). Restoring adds them and never removes or downgrades a record. An older backup without them restores as today.
- [ ] **A4.** The `kept_free` count, with a test per detail.
- [ ] **A5.** Tests: each of the 4 becomes paid and still opens, updates and downloads for a phone with the `Free` record, and for one with a copy but no record; a phone without either sees it as a book to buy; any other book with a `Free` record stays locked (Decision 177); offline and before the first completed store read nothing locks; a backup and restore on an empty install keeps them. The same on Android, iOS and Windows (shared code).

**B. The Worker lets the kept books download**
**Touches, part B:** `worker/stories.ts` (over 20 lines), `worker/kept-free.ts` (new) (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/stories.test.mjs` (over 20 lines), `PRIVACY.md` (under 20 lines)
**Waits for:** none

- [ ] **B1.** `paidDenial`: with no proof, or one the store refuses, `X-Kept-Free: 1` opens the book's package, audio and listening files when the id is on the list. The print files never. The answer is cached as a proven paid file is (`PAID_CACHE`), never in a shared cache.
- [ ] **B2.** Tests: the header opens each of the 4 while paid; it opens no other paid book; without it a paid book still answers 402; the switch off answers as today.
- [ ] **B3.** The `kept_free` event and its details in the closed lists. Check the privacy text; it changes only if this sends anything new about a person (it does not: no id is sent).

**C. Everything that assumes today's 4 free books follows the live list**

*In progress (claimed).*
**Touches, part C:** `src/Dino/DinoReader.App/Testing/FullShelfPlan.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/TestStore.cs` (over 20 lines), `tools/dino/full-shelf-books.json` (under 20 lines), `tools/dino/alexa-book-names.mjs` (under 20 lines), `worker/alexa.test.mjs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreHomeTests.cs` (under 20 lines), `.maestro/dino/*.yaml` (over 20 lines), `tools/desktop-vm/checks/dino-*.ps1` (under 20 lines), `src/Dino/DinoReader.App/Testing/CLAUDE.md` (under 20 lines)
**Waits for:** none

- [x] **C1.** List every place that names a free book (app test data, flows, VM checks, Alexa names) and make each read the live list, or accept either set, so nothing fails on the day the list changes. `StarterUpdate` and the onboarding sample name books by content, not by price, and stay.
- [x] **C2.** Alexa reads the free store books: check that the skill, its favourites and its texts name no book that leaves the list, and that The Little Red Hen and The Tortoise and the Hare play there.
- [ ] **C3.** Prepare the change of the free list as a content change, not merged: `access` in the six books' `book.json`. Write the exact steps here, in this order: the release is out, the minimum version is raised, the 4 store products are on sale in all three stores, then the change.

**Places checked (C1)** (searched the whole repo for the six ids, titles and stems; cloud session s773c-b1, 2026-12-30)

- Test-store data `Testing/FullShelfPlan.cs`: changed: its comments said which of the eight books are free or paid; the plan itself already reads the live list (a paid book without a package is fetched, a free one is downloaded), so no code change. `Testing/TestStore.cs`: stays: the sale state of its four test books comes from `shelf-listing.json` or `fake-purchases`, never from a hard-coded price. `tools/dino/full-shelf-books.json` and `fetch-shelf-packages.mjs`: stay: ids and titles only, the script fetches what the live store sells as paid.
- iOS store flows that must leave one of the live-free-able test books unsold (`ios-store-payments-blocked`, `ios-store-ownership-silent-earlier-plan`, `ios-preview-language`, `ios-store-server-errors`, `dino-plus-page`, `store-preview`, `store-home`) and the rule in `Testing/CLAUDE.md`: changed: the comments and the rule no longer say which of The Gingerbread Man, The Three Little Pigs or The Tortoise and the Hare is free. Each flow leaves at least one of the three unsold, which holds on today's list (Gingerbread and Pigs are free) and on the new one (Tortoise is free; Gingerbread and Pigs stay on the shelf as kept free books once part A is in the build). The one flow that sells two of the three (`ios-store-server-errors`: Gingerbread owned, Tortoise sold) relies on Pigs staying visible, which part A guarantees; read on the day.
- The other iOS and Android flows that sell a test book through `fake-purchases` (`ios-store-locked-shelf-buy`, `ios-store-cancel-download`, `ios-store-payment-required`, `store-locked-shelf-buy`, `store-not-for-sale`, `store-ownership-silent`, `store-server-errors`, `paid-books`, `subscription`): stay: the pretend store decides what is sold and the Android runs read no live list.
- Small findings of review 1, listed and not fixed: `ios-preview-language` needs The Gingerbread Man on the shelf (line 63), so its comment's "or The Tortoise and the Hare" is too wide; the `Testing/CLAUDE.md` rule says one of three must stay unsold, but on today's list the unsold one must be Gingerbread or Pigs (Tortoise is paid today and hidden); "red hen" is not an Alexa synonym (`little red hen` and `hen` are); the new Alexa test adds little over the Slice 457 tests and records no decision that Alexa users lose the four books; `FullShelfPlan` says "fewest paid packages" but the new list needs seven.
- Flows that only open a test book by stem or title (`id: three-little-pigs` and the others, about 80 files, `reel-*`, `store-shot-*`, `farsi-speaker-first-join`, `dino-landscape-shelf`, `dino-tablet-upright-shelf`, ...): stay: they name the book by content.
- **Six flows download The Lion and the Mouse from the live store as a free book (found by review 1): `high-res-choice-phone`, `high-res-choice-tablet`, `high-res-limited-then-wifi`, `premade-audio-past-roar`, `reel-prep` (`reel-lion` runs after it).** The `fetch-audio-pack` hook downloads the book with no purchase proof on a clean install, so once Lion is paid the download is refused and they fail. **Not changed here, on purpose:** the id is also in their `expect-log` lines and two of them need Lion's own pages (the roar, page 2 in German); the two new free books are paid today, so no book is free on both lists, and a flow cannot pass on both days with a fixed id. It needs a new app-side hook value (for example `fetch-audio-pack id=free` that picks a free listed book with the wanted pack) in `Testing/DinoTestCommands*.cs`, which is outside part C's Touches: new work, to plan as its own part before the day. Until then these six are the known break of the list change; on the day they move to The Tortoise and the Hare (`0fa29ae0d09643a9a16a5e586e8c7119`) or The Little Red Hen (`6eff8d779a9542fcafa76ae58ba1e96b`) in the same step as C3, after the store has a Farsi pack and a high-res pack live for it.
- `.maestro/dino/sonos-link-screen.yaml`: not touched (open PR #2801).
- C# tests: `StoreCatalogTests`, `StoreContractTests`, `StoreStoryTests`, `ShopStoryLanguageTests`, `StoreClientQuickSwitchWiringTests`, `BigShelfPlanTests`, `StoreHomeTests`, `FullShelfPlanTests` and the content tests that name a book: stay: each builds its own made-up catalogue or reads the book's content, none reads the live list.
- Alexa: `tools/dino/alexa-book-names.mjs` and its test, both interaction models: stay: a slot value for every book, price never read (see C2). `worker/sonos/views.ts`: stays: a comment example only; the Sonos shelf marks a book free or paid from its `access` in the live list.
- `.github/scripts/store-products.test.mjs`, `tools/dino/stats-page-check/check.mjs`, `tools/dino/DinoReader.BookBuilder`, `tools/dino/onboarding-sample`: stay: made-up fixtures or content only. `StarterUpdate`, `OnboardingDemo`, `OnboardingListenPage`, `onboarding-sample.json`, `build-sample.mjs`: stay (content, as the brief says).
- VM checks `dino-animal-sound`, `dino-left-back`, `dino-store-shots`: stay: they open The Three Little Pigs by id from the package folder, price not read. Phone checks `memory-read`, `read-aloud-card`, `paid-shelf-kept-owned` (the paid books come from `fake-purchases`), `paid-shelf-locked`, `purchase-outcomes`, `book-update`, `book-end`: stay (searched: none reads the live list or names a price).

**Alexa (C2)** checked 2026-12-30: `worker/alexa.ts` marks a book locked only from `item.access === "paid"` of the live list while the paid-books switch is on; no id, title or favourite is written in it, in `alexa-favourites.ts` or in `alexa-purchase.ts`. The two interaction models hold a `DINO_BOOK_TITLE` value for each of the six books (read in `en-GB.json`; `alexa-book-names.mjs --check` needs `content/dino`, not in the cloud: check on the PC), so The Little Red Hen ("red hen") and The Tortoise and the Hare ("tortoise") are known by name today, and play once the live list calls them free. No change of `alexa/skill-package` is needed, so no skill release starts. New test in `worker/alexa.test.mjs`: the six real ids and titles run under today's list and under the new one; a free book plays by its spoken name, a paid one is never a Play.

**Changing the free list (C3)** (written 2026-12-30 from `create-dino-story/SKILL.md`, `store-products-by-hand.md`, `worker/CLAUDE.md`, `.github/CLAUDE.md`, `release-dino.yml`; nothing here was run, and `content/dino` is not in the cloud)

1. **The release with parts A and B is out in all three stores.** The Worker part (B) goes live by itself on merge (Workers Builds). The app release is `release-dino.yml` on the merge to `main` (tag `dino-v<x.y.z>`; Play internal testing, TestFlight and the Windows Store submission are its jobs). Production on each store needs the owner's own go that turn (`home/rules/store-publishing.md`): list what is in review and ask. See it done: `gh run list --workflow release-dino.yml`, then the Play, App Store Connect and Partner Center consoles show the version live (read-only store reads); check on the PC: which command prints the live version per store.
2. **The minimum app version is raised to that release** in the remote config: the R2 object `dinoreader/config.json` of the bucket `readthestupidtext-downloads`, fields `android.minVersion`, `ios.minVersion`, `windows.minVersion` (`worker/CLAUDE.md`, "remote config"): `wrangler r2 object put readthestupidtext-downloads/dinoreader/config.json --file config.json --remote`, after reading the live file with `GET https://dinoreader.sirous.uk/api/app-config`. Done when that GET shows the new `minVersion` for all three. Check on the PC: whether a script or workflow exists for it (none found in `.github/` or `tools/dino`); a config change is live data, so it needs the owner's go.
3. **The 4 store products are on sale in all three stores** (Gingerbread, Pigs, Lion, X Marks the Treasure). `store-products-local.mjs --apply --book <stem>` refuses a book whose `book.json` says `access: "free"` ("no paid book with that folder name"; `store-products.mjs` line 318), so on the PC first set `access` to `paid` in those four folders' `book.json` in the local worktree, **without pushing**, then run `node .github/scripts/store-products-local.mjs --apply --book <stem>` per stem (stems `gingerbread-man`, `three-little-pigs`, `lion-and-the-mouse` and `x-marks-the-treasure`: check on the PC: the real folder names under `content/dino/`), no `--submit`, no `--locales` (making a book's products is not a store write, `store-publishing.md`). Product id: `uk.sirous.dinoreader.book.<stem with _>`. The dispatch `dino-book-store-products.yml` reads the plan row, not this case: not used. See it done: `node .github/scripts/book-store-ready.mjs <stem>` prints `ready` for each store and exits 0; Apple's IAP review takes a day or two (`waiting for Apple review`), Microsoft's price check is the next day: `store-products-local.mjs --check-prices`. Check on the PC: whether the existing products are left alone as `store-products-by-hand.md` says when a book had none.
4. **Only then the change of `access` and its push.** In the six folders: the four above to `"access": "paid"` (with the `productId` the step made, if `book.json` carries one), The Little Red Hen and The Tortoise and the Hare to `"access": "free"`. Push with `node tools/dino/content/content.mjs push` and commit the one-line change of `content.lock` in a PR; on merge `dino-store.yml` `publish-store` (`publish-store-books.mjs --require-sale-products`) holds a paid book whose products are not all ready, uploads a changed book as live + 1, copies free books' files to the public CDN bucket and deletes the paid books' copies from it and purges the cache. Check on the PC: whether `access` is in the content hash (`BookHash`) so the version rises, else the publish sees no change; the new-books push must not announce them. See it done: `GET /api/stories` shows `access` as wanted for the six ids, the four 402 without a proof on `/api/stories/<id>/download`, and the two answer 200.
5. Then run the Device and Windows checks under *Verification* and the iOS flows of part C on the new list.

**Not yet verified (part C)**

- iPhone simulator (`dinoreader-ios-sim.yml`), the seven store flows named above, first on today's list: each passes as before. Then on the new list with the part A build: each still passes, and the shelf shows a book at the start.
- Android emulator and S21, `.maestro/dino/store-home.yaml`, `store-preview.yaml`, `dino-plus-page.yaml`, `ios-preview-language.yaml` (iOS): open as before (their only change is a comment).
- Windows VM (`dino-store-shots.ps1` and the other two named above): nothing in them changed; run once after the list change to see the Pigs package still opens.

## Verification

- `node .github/scripts/test-map.mjs run`.
- Device (S21 and an iPhone build) with the test store: install with the 4 books as free, switch them to paid, restart: all 4 open, one is removed and downloaded again, one updates. A clean install sees them as books to buy.
- Windows VM: the same with `TestStore`.
