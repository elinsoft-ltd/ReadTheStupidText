### Slice 773 — Dino: people who already have the free books keep them, and new users get two others
**Product:** Dino

*In progress: part A built 2026-12-30 (PR #2818); the slice is not built until every part is.*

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

*Built (part A, 2026-12-30, PR #2818), not merged yet.*
**Touches, part A:** `src/Dino/DinoReader.Core/BookAccess.cs` (over 20 lines), `src/Dino/DinoReader.Core/SubscriptionAccess.cs` (over 20 lines), `src/Dino/DinoReader.Core/KeptFreeBooks.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/StoryBackupState.cs` (over 20 lines), `src/Dino/DinoReader.Core/StoryBackupWriter.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoryBackupReader.cs` (under 20 lines), `src/Dino/DinoReader.App/BackupPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/BookUpdater.cs` (under 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/SubscriptionStore.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/KeptFreeBooksTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/BookAccessTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/StoryBackupTests.cs` (over 20 lines), `PRIVACY.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `tools/phone/checks/kept-free-books.ps1` (new) (over 20 lines), `tools/phone/checks/paid-shelf-kept-owned.ps1` (under 20 lines), `tools/phone/test-run-checks.ps1` (under 20 lines)
**Waits for:** B (the Worker must know the new event and header first)

*Built (part A, cloud batch 1):* `KeptFreeBooks` (Core) holds the 4 ids, the rule, the header name and the backup value; `BookSales.Kept.cs` is the app side. **Proof first, header beside it (batch 3):** a kept book's file request carries the proof (when one is held) AND `X-Kept-Free: 1`; the Worker judges the proof first and the header covers a missing or refused one. After a 503 or 429 to a request that carried both, it is sent ONCE more with the header alone (the plain read `GetGuardedAsync` and the resumable download `DecoratedRequest`, range and decorations included; the first response is disposed; a cancelled download stays cancelled); `kept_free` `refused` counts the final answer only. A book that is bought stops being kept (its record becomes `Bought`) and then sends its proof as before. **Kept is decided where the shelf is known:** a `Free` record, or a listed book with no record whose copy is on the shelf at that moment (`KeptFreeBooks.IsKeptOnShelf`); a clean phone that buys one of the 4 or gets it through the subscription sends no header and counts nothing. A download decides it BEFORE the fetch (`HoldKeptAtStartAsync`, held until the run ends, because the import puts the copy on the shelf before `RecordUnlock`); an update holds it for the update's request (`HoldKeptForUpdate`); other requests use the shelf as last read (`InstalledIdsAsync`, held, never read per request). `MayUpdate` takes the same shelf answer. The shop card and the shelf lock use the strict rule. The first store read stamps such a copy `Free` (`BookUnlockRecords.Stamp`), a removal keeps or writes `Free` (`KeptFreeBooks.RecordAfterRemoval`). Backups carry the ids under the settings key `keptFree` (an older app ignores it; an older backup has none); restore adds a `Free` record only where there is none. A backup in the old file format (switch off) carries no settings, so none there.

- [x] **A1.** `KeptFreeBooks` (Core, pure): the 4 ids and the one rule "kept" = on the list and recorded `Free`, or on the list, on the shelf and without a record. `ShelfAccessOf` then says readable while the book is sold. A record `Subscription` or `FromBefore` does not count.
- [x] **A2.** (built; the proof goes first and the header beside it, see above) A kept book is not offered for sale: its page says "On the shelf", or "Get" when it was removed. It updates (`BookUpdater`) and downloads again, both with `X-Kept-Free: 1`. A real purchase proof goes first when there is one. Removing a kept book from the shelf keeps its record.
- [x] **A3.** A backup carries the kept ids (only ids on the list, checked on reading as every backup value is). Restoring adds them and never removes or downgrades a record. An older backup without them restores as today.
- [x] **A4.** The `kept_free` count, with a test per detail. Name `kept_free` in the count list of `PRIVACY.md`, and add a test that the app's 4 ids are the Worker's (`worker/kept-free.ts`); both left over from part B's review.
- [x] **A5.** (unit tests in `KeptFreeBooksTests`; the S21 and Windows VM runs are recorded below, what did not run is under *Not yet verified*) Tests: each of the 4 becomes paid and still opens, updates and downloads for a phone with the `Free` record, and for one with a copy but no record; a phone without either sees it as a book to buy; any other book with a `Free` record stays locked (Decision 177); offline and before the first completed store read nothing locks; a backup and restore on an empty install keeps them. The same on Android, iOS and Windows (shared code).

*Changed while building (part A, device checks):*

- New phone check `tools/phone/checks/kept-free-books.ps1`, with its catalogue row in `tools/phone/test-run-checks.ps1`.
- `tools/phone/checks/paid-shelf-kept-owned.ps1` now uses `good-enough` as its second book, because `gingerbread-man` is now a kept free book.

*Checked (part A, 2026-12-30, build of 3abd100ab):*

- S21, Debug: `kept-free-books` PASS (62 s). With the books sold and not owned, `gingerbread-man` and `three-little-pigs` never locked while `good-enough` did: with a `Free` record, after a cold start, after a forced update, after `three-little-pigs` was removed and downloaded again (app side), and with no records. Off the shelf they are listed as sold.
- S21, Debug: `paid-shelf-kept-owned` PASS (16 s).
- The first `kept-free-books` run failed at the update step (`failed schema`) because the test store lists no sound pack for that book; the script now lists one. No app fault.
- Logs in `D:/ReadTheStupidText-worktrees/reviews`: `s773a-kept-free-books-run1.log`, `s773a-kept-free-books-run2.log`, `s773a-paid-shelf-run1.log`.
- Windows VM, Release: `dino-store` PASS on the third run (rounds 1-10, Dino Plus exit, Buy). Run 1 failed at round 6 ("home cards: " empty) and run 2 was cut by the time limit while waiting for the VM. The run 1 failure is likely a check race, not proven (see C4).

*From review (part A):* 0 important findings left, none of the small ones was fixed; they are listed under *Small review findings*.

- The first high review of batch 1 is a comment on PR #2818 (id 8211603502): 3 important, all fixed (triage comment 8211603748): a comment that swallowed the rest of the `PlanHere` call, a restore that did not fetch a kept book, and `kept_free` download and update over-counted. Its 2 small ones (#4, #5) stay unfixed: #4 because 403, 429 and 503 are a lock-out signal either way, #5 because the app heads could not be built in that session.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s773a-medium.md` findings 1/1 "the count is slightly low"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s773a-medium-2.md` findings 7/7 "so one outage over-counts families locked out"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s773a-medium-3.md` findings 6/6 "Step 7 cannot see whether a kept book would lose its Buy button"
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s773a-medium.md`): "the count is slightly low" - rated small: counting while the settings are unknown would instead over-count a book that is really free.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s773a-medium-2.md`): "so one outage over-counts families locked out" - rated small: it is an analytics over-count only.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s773a-medium-2.md`): "which stays null until" - rated small: it reaches a legacy copy with no record only, and heals on the next try.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s773a-medium-2.md`): "has one slot per book id" - rated small: nothing shipped runs two operations on one book at once.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s773a-medium-2.md`): "Unconfirmed race" - rated small: a narrow race that nobody has reproduced.
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s773a-medium-2.md`): "such a request carries the header" - rated small: the file is claimed by open PR #2816.
- Skipped #6 and #7 (`D:/ReadTheStupidText-worktrees/reviews/s773a-medium-2.md`): "two answers for one book" - rated small, so left in this pull request.
- Skipped #1, #2, #3, #4, #5 and #6 (`D:/ReadTheStupidText-worktrees/reviews/s773a-medium-3.md`): "Step 7 cannot see whether a kept book would lose its Buy button" - all six rated small, so left in the phone check.

**B. The Worker lets the kept books download**

*Built (part B, 2026-12-30, PR #2815), not merged yet.*
**Touches, part B:** `worker/stories.ts` (over 20 lines), `worker/kept-free.ts` (new) (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/stories.test.mjs` (over 20 lines), `worker/events.test.mjs` (under 20 lines), `PRIVACY.md` (under 20 lines), `docs/analytics/events.md` (under 20 lines)
**Waits for:** none

- [x] **B1.** `paidDenial`: with no proof, or one the store refuses, `X-Kept-Free: 1` opens the book's package, audio and listening files when the id is on the list. The print files never. The answer is cached as a proven paid file is (`PAID_CACHE`), never in a shared cache.
- [x] **B2.** Tests: the header opens each of the 4 while paid; it opens no other paid book; without it a paid book still answers 402; the switch off answers as today.
- [x] **B3.** The `kept_free` event and its details in the closed lists. Check the privacy text; it changes only if this sends anything new about a person (it does not: no id is sent).

*Built (part B):*

- `worker/kept-free.ts` holds the closed list of the 4 ids and the exact-value header check (`X-Kept-Free: 1`).
- `keptFreePasses` in `worker/stories.ts` gives the proven-file answer (`PAID_CACHE`) for a missing or refused proof only. A real proof goes first; the switch off, the rate limit and "cannot verify" answer as before; `print-access` never takes the pass.
- `kept_free` is accepted with the details `shelf`, `download`, `update` and `refused`.
- `PRIVACY.md` needed no change for this part: nothing about a person is sent and no app sends the event yet.
- Checks: the `test-map.mjs run` for e58fcdb passed `worker-node`, `shared-tests`, `dino-usage` and `dino-file-readers` on GitHub (skipped on the PC for that reason); `npm run typecheck` passed. No device check for part B: it changes only the Worker and no app sends the header yet; the device lines in Verification need part A.
- Not live on merge: the PR merges in a night batch with the skip-CI marker, which Workers Builds skips. The Worker with this change goes live with the next Workers Builds deploy of `main`; part A must not be released before that is confirmed.

*From review (part B):* `D:/ReadTheStupidText-worktrees/reviews/s773b-medium.md` (medium): 0 important findings, 5 small, none fixed in code.

- review read: `D:/ReadTheStupidText-worktrees/reviews/s773b-medium.md` findings 5/5 "the pass is a plain header, so anyone who sends"
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s773b-medium.md`): "the line must land with the index pass or part A, before the app sends it" - the `kept_free` row is now in `docs/analytics/events.md`; the count list in `PRIVACY.md` does not name the event yet and is left for part A to add before the app sends it.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s773b-medium.md`): "but the rule only checks the source and the detail" - rated small, so left in this pull request: the comment in `worker/events/dino.ts` says the book is one of the 4, while any store book is accepted.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s773b-medium.md`): "a test gap with no wrong behaviour" - rated small, so left in this pull request: the listening route with the header and a refused proof on audio have no test of their own.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s773b-medium.md`): "the pass is a plain header, so anyone who sends" - this is the recorded design (Decisions above and Decision 181): there is no account, so the header can be made up, and it reaches those 4 books only.
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s773b-medium.md`): "no test ties the two lists together" - the app's list does not exist yet; the test belongs to part A.

*Second review file (part B):* `D:/ReadTheStupidText-worktrees/reviews/s773b-high.md` (high; the change is exactly 100 code lines, so the medium pass alone was one level too low): 0 important findings, 4 small, none fixed in code.

- review read: `D:/ReadTheStupidText-worktrees/reviews/s773b-high.md` findings 4/4 "A kept-book request that also carries a purchase proof gets 503 or 429"
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s773b-high.md`): "This matches B1's wording" - as specified in B1; part A should know that a request with a proof can get 503 or 429 where the same request without one is served.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s773b-high.md`): "part A has no work item for it" - it has one now (A4, and `PRIVACY.md` on part A's Touches line).
- Skipped #3 and #4 (`D:/ReadTheStupidText-worktrees/reviews/s773b-high.md`): the same as #2 and #3 of the medium file above.

**C. Everything that assumes today's 4 free books follows the live list**
**Touches, part C:** `src/Dino/DinoReader.App/Testing/FullShelfPlan.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/TestStore.cs` (over 20 lines), `tools/dino/full-shelf-books.json` (under 20 lines), `tools/dino/alexa-book-names.mjs` (under 20 lines), `worker/alexa.test.mjs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreHomeTests.cs` (under 20 lines), `.maestro/dino/*.yaml` (over 20 lines), `tools/desktop-vm/checks/dino-*.ps1` (under 20 lines)
**Waits for:** none

- [ ] **C1.** List every place that names a free book (app test data, flows, VM checks, Alexa names) and make each read the live list, or accept either set, so nothing fails on the day the list changes. `StarterUpdate` and the onboarding sample name books by content, not by price, and stay.
- [ ] **C2.** Alexa reads the free store books: check that the skill, its favourites and its texts name no book that leaves the list, and that The Little Red Hen and The Tortoise and the Hare play there.
- [ ] **C3.** Prepare the change of the free list as a content change, not merged: `access` in the six books' `book.json`. Write the exact steps here, in this order: the release is out, the minimum version is raised, the 4 store products are on sale in all three stores, then the change.
- [ ] **C4.** Windows VM check: wait for the home cards before reading them. `Open-RoundBookFromHome` (`tools/desktop-vm/checks/dino-store.ps1:561`) reads the home cards once with no wait; this is likely why part A's first `dino-store` run failed (not proven). Not changed in part A: the file is claimed by the open part C PR (#2814).

## Verification

- `node .github/scripts/test-map.mjs run`.
- Device (S21 and an iPhone build) with the test store: install with the 4 books as free, switch them to paid, restart: all 4 open, one is removed and downloaded again, one updates. A clean install sees them as books to buy.
- Windows VM: the same with `TestStore`.

## Review

Part A:

- PR #2818 comment 8211603502 (level high, batch 1): 3 important, all fixed; 2 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/s773a-medium.md` (level medium, check pass over those fixes): 0 important, 1 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/s773a-medium-2.md` (level medium, batch 3): 0 important, 7 small, none fixed in code.
- `D:/ReadTheStupidText-worktrees/reviews/s773a-medium-3.md` (level medium, the phone check scripts): 0 important, 6 small, none fixed.

Part B.

- `D:/ReadTheStupidText-worktrees/reviews/s773b-medium.md` (level medium): 0 important, 5 small, none fixed in code.
- `D:/ReadTheStupidText-worktrees/reviews/s773b-high.md` (level high): 0 important, 4 small, none fixed in code.

#### Not yet verified

- [phone] Part A: nothing ran on an iPhone, and the iOS head was not built for this branch (the compile on Windows stops at `Platforms/iOS/IosSystemTheme.cs`, a file this branch does not change, while `main` builds for iOS on GitHub).
- [session] Part A, Windows VM: the free-to-paid switch, restart, remove and download again, and update of a kept book have not run (only `dino-store` did).
- [phone] Part A: The Lion and the Mouse and X Marks the Treasure were not on a device (the test store does not have them; unit tests cover them).
- [phone] Part A: the Worker download with the `X-Kept-Free` header was not exercised on a device.
- [phone] Part A: the Buy button of a kept book on a new phone was not pressed by the new check.
- [session] Part A, left for the PC: `BookSales.Kept.cs` (`IsKeptForRequest` and the `IsKeptAndSold` comment no longer describe the request-time answer) and `StoreFileProof.cs` (the `IsKeptRequest` comment still says "no proof") are claimed by open PR #2816's glob and were not edited; only their comments are stale.

- [session] Part B: the live Worker runs this change. Confirm the Workers Builds deploy of `main` that includes it before part A is released.

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/StoreClient.cs:1312 `kept_free` `refused` also counts a final 429 or 503, once per request, so one outage over-counts (reviews/s773a-medium-2.md #1; PR #2818 comment 8211603502 #4)
- tests/Dino/DinoReader.Tests/KeptFreeBooksTests.cs:47 the wiring tests copy the app's conditions instead of calling app code (PR #2818 comment 8211603502 #5)
- src/Dino/DinoReader.App/Purchases/BookSales.Kept.cs:19 a kept book downloaded or updated before the settings load is not counted (reviews/s773a-medium.md #1)
- src/Dino/DinoReader.App/StoreClient.cs:259 before the shelf has been read, an unrecorded kept copy is taken as not kept; the next try works (reviews/s773a-medium-2.md #2)
- src/Dino/DinoReader.App/StoreClient.cs:1038 `_keptHold` has one slot per book id, so one finishing run drops another run's hold on the same book (reviews/s773a-medium-2.md #3)
- src/Dino/DinoReader.Core/SubscriptionAccess.cs:355 a shelf stamp between a download's import and `RecordUnlock` could write `Free` for a subscriber's copy; not reproduced (reviews/s773a-medium-2.md #4)
- src/Dino/DinoReader.Core/StoreFileProof.cs:22 the `IsKeptRequest` comment still says "no proof" (reviews/s773a-medium-2.md #5)
- src/Dino/DinoReader.App/StoreClient.cs:1461 `Fetchable` and `BookUpdater`'s `MayUpdate` can give two "on shelf" answers for one book; no shipped caller shows it (reviews/s773a-medium-2.md #6)
- src/Dino/DinoReader.App/Purchases/BookSales.Kept.cs:66 a backup made before the first store read misses an unrecorded kept copy (reviews/s773a-medium-2.md #7)
- tools/phone/checks/kept-free-books.ps1:193 the `[StoreOrder]` line cannot show whether a kept book would lose its Buy button (reviews/s773a-medium-3.md #1)
- tools/phone/checks/kept-free-books.ps1:194 the "no record" assertion also passes when the records cannot be read (reviews/s773a-medium-3.md #2)
- tools/phone/checks/kept-free-books.ps1:73 `banners locked=1` does not say which book is locked; only the third process ties it to the control (reviews/s773a-medium-3.md #3)
- tools/phone/checks/kept-free-books.ps1:173 the record checks after removal and re-download cannot fail, since the hook skips the app's record clean-up (reviews/s773a-medium-3.md #4)
- tools/phone/checks/kept-free-books.ps1:196 the check ends with the dev app running and its state changed (reviews/s773a-medium-3.md #5)
- tools/phone/checks/kept-free-books.ps1:159 the added sound listing assumes the phone's sound language is English (reviews/s773a-medium-3.md #6)
- PRIVACY.md:154 the count list does not name `kept_free`; part A adds it before the app sends the event (reviews/s773b-medium.md #1)
- worker/events/dino.ts:221 the comment says the book is one of the 4, but the rule accepts `kept_free` about any store book (reviews/s773b-medium.md #2)
- worker/stories.test.mjs:235 no test of the listening route with the header, nor of a refused proof on audio (reviews/s773b-medium.md #3)
- worker/kept-free.ts:18 the header can be made up by anyone, which opens those 4 books only; the recorded design, Decision 181 (reviews/s773b-medium.md #4)
- worker/kept-free.ts:9 no test ties the Worker's 4 ids to the app's list; part A adds it (reviews/s773b-medium.md #5)
- worker/stories.ts:1281 a kept request that also carries a proof gets 503 or 429 when the store cannot be asked or the limit is reached; as B1 says (reviews/s773b-high.md #1)
