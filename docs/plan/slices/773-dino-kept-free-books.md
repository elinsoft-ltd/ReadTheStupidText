### Slice 773 — Dino: people who already have the free books keep them, and new users get two of them
**Product:** Dino

*2027-01-02 11:16 cleanup check: close. All work items (A1-A7, B1-B3, C1-C4) are done. The free list change (steps under C3) waits on Apple, an outside event, so it is a Watch line in `plan.md` and no longer holds this slice; the checks under Not yet verified stay in `unverified.md`. Read now: App Store serves 1.150.6 (1.152.13 submitted for review 10:21Z, run 53283840081), Google Play page 1.152.4, Microsoft 1.152.7.0; minimum versions android and ios 1.140.4, windows 1.149.0; the 4 old books still `free` and the Hen and the Tortoise `paid` on `/api/stories`; the 4 products `missing` on Play and the App Store (Microsoft unverified); the prepared private branch is still at `0497b20d`. The four products (step 3) do not wait on Apple's review of 1.152.13.*

*2026-12-31 cleanup check (its verdict, keep open for A6 only, came before A6 was built). The free list change waits on the owner's go and is not this slice's work (moved to *Outstanding work* in `plan.md`). The "no release holds part A" blocker of 2026-12-30 is over in part: `dino-v1.152.3` holds A and B and Microsoft serves 1.152.3.0; the App Store (1.150.6) and the Google Play page (1.150.18) do not have it. Minimum versions are not raised (android and ios 1.140.4, windows 1.149.0), the 4 books are still free on the live list, and their products are missing on Google Play and the App Store (Microsoft unverified; Play's answer for X Marks was HTTP 503).*

*Part A is complete: A6 merged as PR #2912 (e954ab3a9), and A7 is done (2027-01-02, PR #3067). Parts A (PR #2818, 23b95abed), B (PR #2815, 2bfa43bed) and C (PR #2814, 7c444253a) are merged. Left: the checks under Not yet verified, and the owner's go for the free list change (C3), which is in Outstanding work.*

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

Owner, 2027-01-02, correcting what the line "New users get 2 free books" was built as (The Little Red Hen and The Tortoise and the Hare as the new free books):

- "I did not want two different books. I said out of the four books that are free, I want to keep two of them free and the other two to be paid ones. So, do not put the other books for free. The two free ones that I want to keep are X Marks the Treasure and Three Little Pigs."

## What is known (read 2026-12-30)

- The live list has 23 books. Free today: The Gingerbread Man `bee62232085d4c1ab50cdf574530f473`, The Three Little Pigs `966400017c494fb5b045786f53852c9e`, The Lion and the Mouse `1ca50c6936cc44788b992726784e8132`, X Marks the Treasure! `a02c0731b7ac475a896e9184f3575e7b`.
- **Corrected 2027-01-02:** X Marks the Treasure! and The Three Little Pigs stay free. Only The Gingerbread Man and The Lion and the Mouse leave the free list. The Little Red Hen `6eff8d779a9542fcafa76ae58ba1e96b` and The Tortoise and the Hare `0fa29ae0d09643a9a16a5e586e8c7119` stay paid. (The 2026-12-30 reading, that the Hen and the Tortoise become free and all 4 leave, was wrong.)
- The record is the preference `dino.book.unlocks` (`SubscriptionStore`), one `BookUnlock` per downloaded book. Copies downloaded before Slice 384 may have none.
- `BookAccess.ShelfAccessOf` locks a sold book whose record is `Free` or missing once a store read has completed. `BookUpdater` updates a sold book only when it is owned. The Worker (`paidDenial` in `worker/stories.ts`) asks a store proof for every file of a paid book.
- Backups carry only `readingSpeed` and `animalSounds` as settings (`BackupSettings`).
- While the paid-books switch is off, every download is recorded `Free`. The closed list of 4 ids below keeps that from opening any other book.

## Decisions

Owner, 2026-12-30 and 2027-01-02 (recorded as Decision 181): the quotes above. The free books are X Marks the Treasure! and The Three Little Pigs.

Decided by this session, shown in the plan the owner answered with "plan it":

- The kept books are a closed list of the 4 ids above, in the app and in the Worker. No other book can ever be opened this way.
- A copy of one of the 4 that is on the shelf with no record at all counts as `Free` too (it can only have come from the free time).
- **How the Worker checks:** the app sends `X-Kept-Free: 1` with a file request, only for a book it holds a `Free` record for. The Worker lets it through only for the 4 ids. It cannot prove the claim, since there is no account and no device token. A made-up request could therefore get those 4 books and nothing else.
- The change of the free list itself is a separate step on the owner's go (see *Outstanding work* in `plan.md`), after a release with parts A and B is out and the minimum app version is raised to it. An older app would lock the 4 books.

## Work

**A. The app counts the old free copies as owned**

*Built (part A, 2026-12-30), merged as PR #2818 (23b95abed); A6 built 2026-12-31, merged as PR #2912 (e954ab3a9).*
**Touches, part A:** `src/Dino/DinoReader.Core/BookAccess.cs` (over 20 lines), `src/Dino/DinoReader.Core/SubscriptionAccess.cs` (over 20 lines), `src/Dino/DinoReader.Core/KeptFreeBooks.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/StoryBackupState.cs` (over 20 lines), `src/Dino/DinoReader.Core/StoryBackupWriter.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoryBackupReader.cs` (under 20 lines), `src/Dino/DinoReader.App/BackupPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/BookUpdater.cs` (under 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/SubscriptionStore.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/KeptFreeBooksTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/BookAccessTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/StoryBackupTests.cs` (over 20 lines), `PRIVACY.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `tools/phone/checks/kept-free-books.ps1` (new) (over 20 lines), `tools/phone/checks/paid-shelf-kept-owned.ps1` (under 20 lines), `tools/phone/test-run-checks.ps1` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs` (under 20 lines), `.maestro/dino/high-res-choice-phone.yaml` (under 20 lines), `.maestro/dino/high-res-choice-tablet.yaml` (under 20 lines), `.maestro/dino/high-res-limited-then-wifi.yaml` (under 20 lines), `.maestro/dino/ios-read-audio.yaml` (under 20 lines), `.maestro/dino/premade-audio-ja.yaml` (under 20 lines), `.maestro/dino/premade-audio-past-roar.yaml` (under 20 lines), `.maestro/dino/premade-audio-starter.yaml` (under 20 lines), `.maestro/dino/premade-audio-zh.yaml` (under 20 lines), `.maestro/dino/reel-lion.yaml` (under 20 lines), `.maestro/dino/reel-pigs-read.yaml` (under 20 lines), `.maestro/dino/reel-prep.yaml` (under 20 lines), `.maestro/dino/text-card-cut-lines.yaml` (under 20 lines)
**Waits for:** B (the Worker must know the new event and header first)

*Built (part A, cloud batch 1):* `KeptFreeBooks` (Core) holds the 4 ids, the rule, the header name and the backup value; `BookSales.Kept.cs` is the app side. **Proof first, header beside it (batch 3):** a kept book's file request carries the proof (when one is held) AND `X-Kept-Free: 1`; the Worker judges the proof first and the header covers a missing or refused one. After a 503 or 429 to a request that carried both, it is sent ONCE more with the header alone (the plain read `GetGuardedAsync` and the resumable download `DecoratedRequest`, range and decorations included; the first response is disposed; a cancelled download stays cancelled); `kept_free` `refused` counts the final answer only. A book that is bought stops being kept (its record becomes `Bought`) and then sends its proof as before. **Kept is decided where the shelf is known:** a `Free` record, or a listed book with no record whose copy is on the shelf at that moment (`KeptFreeBooks.IsKeptOnShelf`); a clean phone that buys one of the 4 or gets it through the subscription sends no header and counts nothing. A download decides it BEFORE the fetch (`HoldKeptAtStartAsync`, held until the run ends, because the import puts the copy on the shelf before `RecordUnlock`); an update holds it for the update's request (`HoldKeptForUpdate`); other requests use the shelf as last read (`InstalledIdsAsync`, held, never read per request). `MayUpdate` takes the same shelf answer. The shop card and the shelf lock use the strict rule. The first store read stamps such a copy `Free` (`BookUnlockRecords.Stamp`), a removal keeps or writes `Free` (`KeptFreeBooks.RecordAfterRemoval`). Backups carry the ids under the settings key `keptFree` (an older app ignores it; an older backup has none); restore adds a `Free` record only where there is none. A backup in the old file format (switch off) carries no settings, so none there.

- [x] **A1.** `KeptFreeBooks` (Core, pure): the 4 ids and the one rule "kept" = on the list and recorded `Free`, or on the list, on the shelf and without a record. `ShelfAccessOf` then says readable while the book is sold. A record `Subscription` or `FromBefore` does not count.
- [x] **A2.** (built; the proof goes first and the header beside it, see above) A kept book is not offered for sale: its page says "On the shelf", or "Get" when it was removed. It updates (`BookUpdater`) and downloads again, both with `X-Kept-Free: 1`. A real purchase proof goes first when there is one. Removing a kept book from the shelf keeps its record.
- [x] **A3.** A backup carries the kept ids (only ids on the list, checked on reading as every backup value is). Restoring adds them and never removes or downgrades a record. An older backup without them restores as today.
- [x] **A4.** The `kept_free` count, with a test per detail. Name `kept_free` in the count list of `PRIVACY.md`, and add a test that the app's 4 ids are the Worker's (`worker/kept-free.ts`); both left over from part B's review.
- [x] **A5.** (unit tests in `KeptFreeBooksTests`; the S21 and Windows VM runs are recorded below, what did not run is under *Not yet verified*) Tests: each of the 4 becomes paid and still opens, updates and downloads for a phone with the `Free` record, and for one with a copy but no record; a phone without either sees it as a book to buy; any other book with a `Free` record stays locked (Decision 177); offline and before the first completed store read nothing locks; a backup and restore on an empty install keeps them. The same on Android, iOS and Windows (shared code).
- [x] **A6.** The Debug hook `fetch-audio-pack` fetches a kept-free book with `X-Kept-Free: 1` (it records the book `Free` first), so `premade-audio-past-roar`, `reel-prep` and `reel-lion` still get The Lion and the Mouse and its audio pack once it is paid. `high-res-choice-phone`, `high-res-choice-tablet` and `high-res-limited-then-wifi` ask for The Lion and the Mouse and The Little Red Hen: with A6 and the new free list both download and open, so correct their header comments (they say exactly one is free) and run them. Six more flows fetch the audio pack of a book that turns paid and need the same: `premade-audio-starter`, `premade-audio-ja`, `premade-audio-zh`, `reel-pigs-read`, `ios-read-audio` (The Three Little Pigs; its line 3 still says "free book") and `text-card-cut-lines` (The Gingerbread Man). Run them too, also on the new list. Not built by PR #2818, which merged before this item reached main.
  - Built (cloud batch s773a-b1; run results below): `FetchAudioPackAsync` calls `BookSales.RestoreKept([storeId])` before the list, book and pack requests (a listed id with no record gets `Free`; an existing record and any unlisted book stay as they are). The three `high-res-*` flows now fetch and open The Lion and the Mouse only (one `open-book`, so no second reading screen), with their header comments corrected; the comments of `ios-read-audio`, `reel-prep` and `reel-lion` no longer call the book free.
  - Checked (2026-12-31, build key `6a49995fc361`, today's live list, where the 4 books are still free). Some flows did not finish or start; they are listed under *Not yet verified*.
    - Phone emulator PASS: `premade-audio-starter` 78.8 s, `premade-audio-ja` 91.8 s, `premade-audio-past-roar` 62.3 s (`HOOK fetch-audio-pack ok 1ca50c6936cc44788b992726784e8132 fa v7`), `high-res-choice-phone` 55.4 s, `premade-audio-zh` 85.9 s.
    - Tablet emulator PASS: `high-res-choice-tablet` 156.5 s (`[HighRes] choice 1ca50c69... v27 device=Tablet network=Unmetered highres=True size=High`).
    - iOS simulator PASS: `ios-read-audio` 305 s, 46 premade clip lines (https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52988867277).
    - PC: `test-map.mjs run` PASS, 9 groups, 2991 test cases; the Android Debug and Windows Debug app builds had 0 errors.
    - Logs: `D:/ReadTheStupidText-worktrees/reviews/s773a-a6-device`, `D:/ReadTheStupidText-worktrees/reviews/s773a-device`; the tablet pass is in `D:/ReadTheStupidText-worktrees/reviews/s773a-2-highres.log`.
  - Analytics, A6: none: the hook exists only in Debug builds, which never send analytics.
- [x] **A7.** (added 2027-01-01 by Slice 815, from board card `slice-773/part-A/bug-a6-highres-flow`) `.maestro/dino/high-res-limited-then-wifi.yaml` waits 60 s for the first book on the shelf (`StoryTile`), likely too short on a busy PC. Raise the wait, then run `run-flows.ps1 -App dino -Instance tablet -Flow high-res-limited-then-wifi,high-res-swap-on-wifi` to a pass. Logs of the failed tries: `D:/ReadTheStupidText-worktrees/reviews/slice-773-a6-highres-20261231.log`, `slice-773-a6-highres-rerun-runner.log`.
  - Built (2027-01-02): the first `StoryTile` wait in `high-res-limited-then-wifi.yaml` is 180 s instead of 60 s. Cause, read from the old logs: a slow emulator on the first start after `clearState` (2026-12-31: first frame after 31 s, the books on the shelf after more than 60 s; the screenshot at the failure showed the shelf filled; the same build and flow passed that wait in the rerun, which was cut only by the run's time budget). No app bug.
  - Checked (2027-01-02, tablet emulator): `run-flows.ps1 -App dino -Instance tablet -Flow high-res-limited-then-wifi,high-res-swap-on-wifi` PASS 2 of 2 (39.9 s, 42.9 s); log `D:/ReadTheStupidText-worktrees/reviews/s773a7-device.log`.
  - Analytics, A7: none: a test flow only.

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
- review read: `D:/ReadTheStupidText-worktrees/reviews/s773a-2-medium.md` findings 1/1 "but they are never requested"
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s773a-2-medium.md`): "but they are never requested" - rated small: a comment only, no effect when the flow runs, and the 402 wording is older than this change.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s773a7-medium.md` findings 1/1 "Sibling flows still wait only 60 s for StoryTile after clearState"
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s773a7-medium.md`): "Sibling flows still wait only 60 s for StoryTile after clearState" - rated small, so not fixed in A7's pull request and listed under *Small review findings*.

**B. The Worker lets the kept books download**

*Built (part B, 2026-12-30), merged as PR #2815 (2bfa43bed).*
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
- Verified live (read 2026-12-30): the Workers Builds check on 47fa853a8 succeeded (2026-12-30T09:34:56Z); that commit contains part B (2bfa43bed).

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

*Built (part C, 2026-12-30), merged as PR #2814 (7c444253a); the free list change is prepared, not live.*
**Touches, part C:** `src/Dino/DinoReader.App/Testing/FullShelfPlan.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/TestStore.cs` (over 20 lines), `tools/dino/full-shelf-books.json` (under 20 lines), `tools/dino/alexa-book-names.mjs` (under 20 lines), `worker/alexa.test.mjs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreHomeTests.cs` (under 20 lines), `.maestro/dino/*.yaml` (over 20 lines), `tools/desktop-vm/checks/dino-*.ps1` (under 20 lines), `src/Dino/DinoReader.App/Testing/CLAUDE.md` (under 20 lines)
**Waits for:** none

- [x] **C1.** List every place that names a free book (app test data, flows, VM checks, Alexa names) and make each read the live list, or accept either set, so nothing fails on the day the list changes. `StarterUpdate` and the onboarding sample name books by content, not by price, and stay.
  `premade-audio-past-roar`, `reel-prep` and `reel-lion` need The Lion and the Mouse itself and are carried by A6 (part A, built in PR #2912).
- [x] **C2.** Alexa reads the free store books: check that the skill, its favourites and its texts name no book that leaves the list, and that The Little Red Hen and The Tortoise and the Hare play there.
- [x] **C3.** Prepare the change of the free list as a content change, not merged: `access` in the six books' `book.json`. Write the exact steps here, in this order: the release is out, the minimum version is raised, the 4 store products are on sale in all three stores, then the change.
- [x] **C4.** Windows VM check: wait for the home cards before reading them. `Open-RoundBookFromHome` (`tools/desktop-vm/checks/dino-store.ps1:561`) reads the home cards once with no wait; this is likely why part A's first `dino-store` run failed (not proven). Not changed in part A: the file is claimed by the open part C PR (#2814).

*Built (part C):*

- `high-res-choice-phone`, `high-res-choice-tablet` and `high-res-limited-then-wifi` ask for both The Lion and the Mouse and The Little Red Hen, so the free one downloads and opens on either list. Their `fetch-audio-pack ok` marker no longer names a book id, and the limited flow now ends with `stopApp`.
- Comments only in seven store flows and `FullShelfPlan.cs`; the store-flow rule in `Testing/CLAUDE.md` no longer says which test book is free. One new test in `worker/alexa.test.mjs` (C2). No product code changed.
- Changed while building: A6 was added to part A for the three flows that need Lion's own pages (found by review 1).
- C3 is prepared, not merged: private repo branch `prepared/773-free-list`, no PR. The free list is unchanged; changing it is an owner step on their go.
- C4 built: `Open-RoundBookFromHome` in `tools/desktop-vm/checks/dino-store.ps1` waits up to 10 seconds (`Test-WaitMet`) for at least one home card before its first read; with no card the existing `FAIL the store home leads to no page of ...` still throws. Windows VM, Release, 2026-12-30: `dino-store` PASS on the second run (rounds 1-10; rounds 6-10 went through `Open-RoundBookFromHome`). The first run spent its 10 minutes on the app build and gave no result. The cause of part A's run 1 failure stays likely, not proven. Evidence: `D:/ReadTheStupidText-worktrees/reviews/s773c-device/dino-store-run2.log`.
- Analytics, part C: `none: tests, flows and text only`.
- Checks: the `test-map.mjs run` groups pass on the PC (record `D:/ReadTheStupidText-worktrees/reviews/s773c-tests.json`), flow lint 0 findings, `alexa-book-names.mjs --check` passes with the private content pulled. No iOS run was made.

**Places checked (C1)** (searched the whole repo for the six ids, titles and stems; cloud session s773c-b1, 2026-12-30)

- Test-store data `Testing/FullShelfPlan.cs`: changed: its comments said which of the eight books are free or paid; the plan itself already reads the live list (a paid book without a package is fetched, a free one is downloaded), so no code change. `Testing/TestStore.cs`: stays: the sale state of its four test books comes from `shelf-listing.json` or `fake-purchases`, never from a hard-coded price. `tools/dino/full-shelf-books.json` and `fetch-shelf-packages.mjs`: stay: ids and titles only, the script fetches what the live store sells as paid.
- iOS store flows that must leave one of the live-free-able test books unsold (`ios-store-payments-blocked`, `ios-store-ownership-silent-earlier-plan`, `ios-preview-language`, `ios-store-server-errors`, `dino-plus-page`, `store-preview`, `store-home`) and the rule in `Testing/CLAUDE.md`: changed: the comments and the rule no longer say which of The Gingerbread Man, The Three Little Pigs or The Tortoise and the Hare is free. Each flow leaves at least one of the three unsold, which holds on today's list (Gingerbread and Pigs are free) and on the new one (Tortoise is free; Gingerbread and Pigs stay on the shelf as kept free books once part A is in the build). The one flow that sells two of the three (`ios-store-server-errors`: Gingerbread owned, Tortoise sold) relies on Pigs staying visible, which part A guarantees; read on the day. `ios-preview-language` needs The Gingerbread Man itself: visible on today's list, kept free after part A.
- The other iOS and Android flows that sell a test book through `fake-purchases` (`ios-store-locked-shelf-buy`, `ios-store-cancel-download`, `ios-store-payment-required`, `store-locked-shelf-buy`, `store-not-for-sale`, `store-ownership-silent`, `store-server-errors`, `paid-books`, `subscription`): stay: the pretend store decides what is sold and the Android runs read no live list.
- Small findings of the reviews, left as they are: the new Alexa test adds little over the Slice 457 tests; the eight books of `FullShelfPlan` were not picked again, so on the new list a run fetches seven paid packages.
- Flows that only open a test book by stem or title (`id: three-little-pigs` and the others, about 80 files, `reel-*` except the two below, `store-shot-*`, `farsi-speaker-first-join`, `dino-landscape-shelf`, `dino-tablet-upright-shelf`, ...): stay: they name the book by content. The six of them that also fetch a live audio pack are named in A6.
- **Five flows fetch The Lion and the Mouse from the live store as a free book, and `reel-lion` reads what `reel-prep` installed (found by review 1).**
  - `high-res-choice-phone`, `high-res-choice-tablet`, `high-res-limited-then-wifi`: changed. Each asks for Lion and The Little Red Hen (`6eff8d779a9542fcafa76ae58ba1e96b`), one of which is free on either list: that one downloads and opens, the other is refused, which fails no flow. **One assertion is weaker:** `HOOK fetch-audio-pack ok` no longer names the book id and language, because either book can be the downloaded one; it is still written only for a download, so a flow fails when neither lands. The `[HighRes]` size lines are also written by the refused book (before its request), so they are not tied to the downloaded book: the rule is the same for both, but a downloaded book that lost its high-res pack would be missed.
  - `high-res-swap-on-wifi` runs after `high-res-limited-then-wifi` and names no pending book, so it takes either: unchanged.
  - `premade-audio-past-roar`, `reel-prep`, `reel-lion`: unchanged, they need Lion's own pages and wait on A6. Read from the code, not run: once Lion is paid, a phone that does not already hold it is refused the book in `premade-audio-past-roar`; `reel-prep` gets the book from its copied package (`full-shelf`), and its German pack request is what is refused, so `reel-lion` then has no German clips.
- `.maestro/dino/sonos-link-screen.yaml`: not touched (open PR #2801).
- C# tests: `StoreCatalogTests`, `StoreContractTests`, `StoreStoryTests`, `ShopStoryLanguageTests`, `StoreClientQuickSwitchWiringTests`, `BigShelfPlanTests`, `StoreHomeTests`, `FullShelfPlanTests` and the content tests that name a book: stay: each builds its own made-up catalogue or reads the book's content, none reads the live list.
- Alexa: `tools/dino/alexa-book-names.mjs` and its test, both interaction models: stay: a slot value for every book, price never read (see C2). `worker/sonos/views.ts`: stays: a comment example only; the Sonos shelf marks a book free or paid from its `access` in the live list.
- `.github/scripts/store-products.test.mjs`, `tools/dino/stats-page-check/check.mjs`, `tools/dino/DinoReader.BookBuilder`, `tools/dino/onboarding-sample`: stay: made-up fixtures or content only. `StarterUpdate`, `OnboardingDemo`, `OnboardingListenPage`, `onboarding-sample.json`, `build-sample.mjs`: stay (content, as the brief says).
- VM checks `dino-animal-sound`, `dino-left-back`, `dino-store-shots`: stay: they open The Three Little Pigs by id from the package folder, price not read. Phone checks `memory-read`, `read-aloud-card`, `paid-shelf-kept-owned` (the paid books come from `fake-purchases`), `paid-shelf-locked`, `purchase-outcomes`, `book-update`, `book-end`: stay (searched: none reads the live list or names a price).

**Alexa (C2)** checked 2026-12-30: `worker/alexa.ts` marks a book locked only from `item.access === "paid"` of the live list while the paid-books switch is on; no id, title or favourite is written in it, in `alexa-favourites.ts` or in `alexa-purchase.ts`. The two interaction models hold a `DINO_BOOK_TITLE` value for each of the six books (read in `en-GB.json`; `alexa-book-names.mjs --check` passes on the PC with the private content pulled), so The Little Red Hen ("little red hen") and The Tortoise and the Hare ("tortoise") are known by name today, and play once the live list calls them free. No change of `alexa/skill-package` is needed, so no skill release starts. New test in `worker/alexa.test.mjs`: the six real ids and titles run under today's list and under the new one; a free book plays by its spoken name, a paid one is never a Play.

**For the owner to know (not a decision):** Alexa has no per-phone record, so after the change nobody can play Gingerbread or Lion there without buying. This follows from the owner's quote being about phones.

**Changing the free list (C3)** (checked on the PC 2026-12-30; the change is prepared, not live)

**The prepared change:** private repo `elinsoft-ltd/dino-content`, branch `prepared/773-free-list`, commit `8fe4f5361ae97e57f5211089554f447f455f506a` (2027-01-02: narrowed to the owner's correction): two `book.json`, no PR, not merged, and no public `content.lock` names it. `gingerbread-man` and `lion-and-mouse` go from `free` to paid (no `access` key); `three-little-pigs`, `x-marks-the-treasure`, `little-red-hen` and `tortoise-and-hare` are as on `main`. No version bump: `access` is not in the book hash.

**The publisher will not protect these 2.** Its hold (`holdUnsellable`) covers only new books, so merging the change publishes them as paid even with no product to buy. Step 3 must be proven before step 4.

*Read 2026-12-31: `dino-v1.152.3` (and `dino-ios-v1.152.3`) holds A and B; Microsoft serves 1.152.3.0, the App Store 1.150.6 and the Google Play page 1.150.18, both without A. Step 3's proof line: Google Play and App Store `missing` for all four (exit 1).*

*Read 2027-01-02 (go given): public are App Store 1.150.6 (without A and B), Google Play page 1.152.4 and Microsoft 1.152.7.0 (both with A and B). 1.152.13 waits for Apple's review with release after approval on. The lowest versions holding A and B are `dino-v1.151.0` and `dino-ios-v1.152.0`, so `1.152.0` works as the minimum on all three. Minimums read unchanged (android and ios 1.140.4, windows 1.149.0). Slice 828 is in no `dino-v` release yet.*

1. **The release with parts A and B is out in all three stores** (A and B are merged, PRs #2818 and #2815; no release with them is confirmed). B's Worker is live (Workers Builds succeeded on 47fa853a8, read 2026-12-30). (Replaced 2027-01-02: releases holding part A exist and Google Play and Microsoft serve one; the App Store does not yet.) `release-dino.yml` sends Play to the internal track only; Play production and the App Store (`appstore-submit.yml`) need the owner's go. See it done, per store: App Store `https://itunes.apple.com/lookup?id=6825053435&country=gb` (`results[0].version`); Play `https://play.google.com/store/apps/details?id=uk.sirous.dinoreader` (read off the page, not an API); Microsoft `https://displaycatalog.mp.microsoft.com/v7.0/products?bigIds=9N9VHRLCZXN5&market=US&languages=en-us` (`PackageFullName`).
2. **Raise the minimum app version to that release (live config write, owner's go).** It is `dinoreader/config.json` in the R2 bucket `readthestupidtext-downloads` (keys `android`, `ios`, `windows`, each `minVersion`, `latestVersion`). Read the live file with `npx wrangler r2 object get readthestupidtext-downloads/dinoreader/config.json --file config.json --remote` (without `--remote` wrangler reads its local copy), raise each `minVersion`, then `npx wrangler r2 object put readthestupidtext-downloads/dinoreader/config.json --file config.json --remote`. See it done on `https://dinoreader.sirous.uk/api/app-config`. A bad file means no forced update. Read 2026-12-30: android 1.140.4, ios 1.140.4, windows 1.149.0 (its `latestVersion` 1.136.3 is below its own minimum).
3. **Put the 2 products on sale in all three stores** (owner's go 2027-01-02: "yes" to selling at 0.99 USD on Google Play, the App Store and the Microsoft Store with Apple's review, then narrowed to these two). Product ids: `uk.sirous.dinoreader.book.` plus `gingerbread_man`, `lion_and_mouse`; never `three_little_pigs` or `x_marks_the_treasure`. **Done 2027-01-02, read back 12:22 UTC:** The Gingerbread Man: Google Play active at 0.99 USD, App Store `WAITING_FOR_REVIEW` at 0.99, Microsoft published at 0.99 (add-on `9NHLM6R9X3S1`). The Lion and the Mouse: Play active at 0.99, App Store `WAITING_FOR_REVIEW` at 0.99, Microsoft in `Release` (add-on `9PK8TH3W9N8P`, not yet in the public catalogue). No product exists for the two free books on Play or the App Store; 1.152.13 stayed `WAITING_FOR_REVIEW`. The first Gingerbread Man run was stopped half way and its rerun left the Apple price empty; the script was fixed the same day. Left before step 4: both App Store products approved, and Lion's Microsoft price read. The scripts need a content folder where the books are already paid (on today's content they refuse), so first make one, with nothing committed or pushed:
   ```bash
   git fetch origin
   git worktree add -b chore/773-free-list ../ReadTheStupidText-worktrees/773-free-list origin/main
   cd ../ReadTheStupidText-worktrees/773-free-list
   npm ci --prefix tools/dino/content --ignore-scripts    # a new worktree has no packages; pull and push need them
   node tools/dino/content/content.mjs pull --own --dir content/dino --include "*/story.md"
   git -C content/dino fetch origin main prepared/773-free-list
   git -C content/dino merge --squash origin/prepared/773-free-list   # three-way, commits nothing
   git -C content/dino reset -q                                      # back to plain changes
   git -C content/dino diff --stat          # expect the two book.json
   ```
   If the merge reports a conflict, another change touched those lines: redo the two lines by hand. Then once per book, each as its own command with the stem written out (the store guard counts a shell variable as a write): `node .github/scripts/store-products-local.mjs --apply --book <stem> --content content/dino` (without `--apply` it is a dry run).

   The products can be made before the release is public: today's users see no change in the app, which asks a store only for the products of books the live list marks paid (`BookAccess`), and the live list marks these two free (read 2027-01-02: `access` free, no price product, nothing unlocking them). Not checked: whether Apple's own App Store page lists the new purchases.

   `dino-book-store-products.yml` does not fit: these books have no `book-plan.md` row. App Store products also need review approval (`store-products-by-hand.md`). **Proof**, in the same worktree (it loads the store keys from the secrets store, then runs the read-only check):
   ```bash
   node --input-type=module -e "import { spawnSync } from 'node:child_process'; import { loadStoreEnv } from './.github/scripts/store-products-local.mjs'; process.exit(spawnSync(process.execPath, ['.github/scripts/book-store-ready.mjs', ...process.argv.slice(1)], { env: { ...process.env, ...loadStoreEnv() }, stdio: 'inherit' }).status ?? 1);" -- gingerbread-man lion-and-mouse --content content/dino
   ```
   It exits 0 when both are on sale (Play buy option `ACTIVE`, Apple `APPROVED`; Microsoft is information only, and its add-on state cannot be confirmed through the API). Next day: `node .github/scripts/store-products-local.mjs --check-prices`.
4. **Only then push and merge the change (live data, owner's go).** Step 3 can wait days for App Store review: if `git fetch origin && git diff --quiet HEAD origin/main -- content.lock` now fails in that worktree, `content.lock` moved, so redo step 3's block in a new worktree (new folder and branch name) before pushing; the old lock would drop the other book's change. From this merge on, every app that holds Slice 828 starts showing families who already had the app its one-time message ("Your books stay yours"): it reads the live list and shows once one of the 4 old free books is no longer free (two will be). An app without Slice 828 shows nothing, so make the change after a release with Slice 828 is out if those families should see it on the day (added 2027-01-02).
   ```bash
   node tools/dino/content/content.mjs push --dir content/dino --dry-run
   node tools/dino/content/content.mjs push --dir content/dino --title "Slice 773: free list change" --slice 773
   ```
   `push` commits the change itself; with nothing to commit it pushes nothing. Commit `content.lock` and open a PR to `main`. Merge the private repo's PR first: review it (`code-review-pass`), list that review file in the public PR's `## Review`, and merge it with a merge commit, never a squash, because the merge check refuses the public PR until the commit on `content.lock`'s first line is on `dino-content` `main`. Then merge the public PR; that starts `dino-store.yml`. The publisher writes `access` into the live `meta.json` (a metadata-only refresh, only when the live version matches) and removes the newly paid books' public copies. Not known: whether the new-books push can announce these books. See it done: `GET /api/stories` shows `access` paid for The Gingerbread Man and The Lion and the Mouse and free for The Three Little Pigs and X Marks the Treasure!, the two paid ones answer 402 without a proof on `/api/stories/<id>/download`, the two free ones 200. Then delete `prepared/773-free-list`.
5. Then run the Device and Windows checks under *Verification* and the iOS flows of part C on the new list. Also look at the two iOS tour flows (`ios-onboarding-tour.yaml`, `ios-fold-onboarding-tour.yaml`): they pick the 2nd Free books card by position (Slice 778: docs/plan/slices/778-dino-tour-two-stops.md).

The products of The Gingerbread Man and The Lion and the Mouse are the only ones step 3 makes. Run on 2027-01-02 from a fresh worktree: step 3's folder and `--apply`, and step 4's `push --dry-run` (`0 binary files` and `left alone` lines are expected with only text pulled). The push, PRs and merges were not run.

**Open items after the correction (2027-01-02, read from the code):**

- No app or Worker code change is needed. The closed list of 4 kept ids (`KeptFreeBooks`, `worker/kept-free.ts`) is harmless for the 2 that stay free: the kept header matters only for a sold book, and `kept_free` counts sold books only. Slice 828's message names and counts no book, shows once one of the 4 is sold, and stays true with 2 (its covers may include a book that is still free).
- Store listing texts say "Four illustrated stories are free" and "Four free stories" (`docs/store-listings/dino/`, every language file that says it): they become two, sent to a store only on the owner's ask.
- `ios-preview-language.yaml` needs The Gingerbread Man on the shelf because it is free today; run it, and the two iOS tour flows, on the new list.

**Not yet verified (part C)**

- iPhone simulator (`dinoreader-ios-sim.yml`), the seven store flows named above, first on today's list: each passes as before. Then on the new list with the part A build: each still passes, and the shelf shows a book at the start.
- Android emulator, `high-res-choice-phone.yaml`, `high-res-choice-tablet.yaml`, `high-res-limited-then-wifi.yaml` then `high-res-swap-on-wifi.yaml`. Run on the emulators on 2026-12-30 on today's list: the first three pass (Lion downloads and opens, the Hen is refused, Lion stays on screen). `high-res-swap-on-wifi` first failed 2 of 2 on a missing `fetching the high-res pack of` line, because the limited flow left the app alive and that process fetched as Wi-Fi came back; the limited flow now ends with `stopApp`. After that the swap flow's own process logs the fetch and the swap of three packs, but the 10-minute budget ended the run in its last wait. The complete pass of the pair is done (2027-01-02, item A7: PASS 2 of 2). The four flows on the new list (Lion downloads as a kept book, the Hen is refused): not run, only possible after the list change.
- `premade-audio-past-roar`, `reel-prep`, `reel-lion`: not changed or run by part C; carried by A6 (`premade-audio-past-roar` passed on 2026-12-31, the two reel flows are listed under part A).
- The C3 commands as a sequence: not run. Only step 3's proof line was run alone (2026-12-30, read-only, from this worktree): exit 1, all four `missing` on Play and the App Store, as expected before step 3.
- Android emulator and S21, `.maestro/dino/store-home.yaml`, `store-preview.yaml`, `dino-plus-page.yaml`, `ios-preview-language.yaml` (iOS): open as before (their only change is a comment).
- Windows VM (`dino-store-shots.ps1` and the other two named above): nothing in them changed; run once after the list change to see the Pigs package still opens.

*From review (part C):* five medium passes and one high pass, findings files under `D:/ReadTheStupidText-worktrees/reviews/`.

- review read: `D:/ReadTheStupidText-worktrees/reviews/s773c-medium.md` findings 6/6 "five-plus Android flows download The Lion and the Mouse from the LIVE store as a free book"
- Applied (`D:/ReadTheStupidText-worktrees/reviews/s773c-medium.md`, 1 important, 5 small): all fixed. For #1 the three high-res flows accept either book; `premade-audio-past-roar`, `reel-prep` and `reel-lion` wait on A6.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s773c-medium-2.md` findings 4/4 "the plan for the day contradicts the reason given."
- Applied (`D:/ReadTheStupidText-worktrees/reviews/s773c-medium-2.md`, 0 important, 4 small): all fixed, in this file's wording.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s773c-medium-3.md` findings 8/8 "The proof command for step 3 fails as written: nothing loads the store keys."
- Applied (`D:/ReadTheStupidText-worktrees/reviews/s773c-medium-3.md`, 3 important, 5 small): all fixed (the C3 step commands and order, the flows' header comments, A6 naming the three flows).
- Known weakness that stays: in the three high-res flows the `[HighRes]` size lines can come from the refused book alone, so a downloaded book with no live high-res pack would still pass. The flow headers say so.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s773c-medium-4.md` findings 2/2 "Comment only; no runtime effect."
- review read: `D:/ReadTheStupidText-worktrees/reviews/s773c-high.md` findings 2/2 "No important findings, 2 small." High pass over the whole branch, because it grew past 100 code lines. #1 (six pack-fetching flows not named in A6): added to A6. #2 (`Testing/CLAUDE.md:15`, the unsold-book limit depends on the live list, not on part A): small, left.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s773c-medium-4.md`): "Comment only; no runtime effect." - rated small by a pass with no important finding, so listed below and left as it is in this pull request.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s773c-medium-4.md`): "Nothing shipped reaches this: it needs A6 (not built) and is a Debug test hook." - rated small, so listed below; whoever builds A6 checks it when running the three flows.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s773c-b3-medium-2.md` findings 2/2 "the wait ends at the first home card, so a home still drawing could give a partial `$names`" (cloud pass on C4, 0 important).
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s773c-b3-medium-2.md`): "the wait ends at the first home card" - small: the failure seen was zero cards, which the wait covers.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s773c-b3-medium-2.md`): "the 10 s timeout is a bare number and its result is dropped" - small: the `FAIL` after it reports the case.

#### Small review findings (not fixed)

- 2 lines, moved to docs/plan/small-findings.md

*2026-12-31: moved to Outstanding work in `plan.md` (an owner step, not this slice's work). First blocker now: part A is not yet on the App Store or in Google Play production; the line below is the 2026-12-30 record.*

**You:** nothing now: go given 2027-01-02 (owner: "773 go", to the question of changing which books are free for new users). It does not skip the order and names no store. Left, in order (*Changing the free list (C3)* above): Apple approves 1.152.13 (submitted, releases by itself), the minimum app version is raised, the two products are on sale (step 3), then the change.

## Verification

- `node .github/scripts/test-map.mjs run`.
- Device (S21 and an iPhone build) with the test store: install with the 4 books as free, switch 2 of them to paid, restart: all 4 open, one is removed and downloaded again, one updates. A clean install sees the 2 as books to buy and the other 2 as free.
- Windows VM: the same with `TestStore`.

## Review

Part A:

- PR #2818 comment 8211603502 (level high, batch 1): 3 important, all fixed; 2 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/s773a-medium.md` (level medium, check pass over those fixes): 0 important, 1 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/s773a-medium-2.md` (level medium, batch 3): 0 important, 7 small, none fixed in code.
- `D:/ReadTheStupidText-worktrees/reviews/s773a-medium-3.md` (level medium, the phone check scripts): 0 important, 6 small, none fixed.
- `D:/ReadTheStupidText-worktrees/reviews/s773a-2-medium.md` (level medium, item A6): 0 important, 1 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/s773a7-medium.md` (level medium, item A7): 0 important, 1 small, not fixed.

Part B.

- `D:/ReadTheStupidText-worktrees/reviews/s773b-medium.md` (level medium): 0 important, 5 small, none fixed in code.
- `D:/ReadTheStupidText-worktrees/reviews/s773b-high.md` (level high): 0 important, 4 small, none fixed in code.

#### Not yet verified

- [phone] Part A: nothing ran on an iPhone, and the iOS head was not built for this branch (the compile on Windows stops at `Platforms/iOS/IosSystemTheme.cs`, a file this branch does not change, while `main` builds for iOS on GitHub).
- [session] Part A, Windows VM: the free-to-paid switch, restart, remove and download again, and update of a kept book have not run (only `dino-store` did).
- [phone] Part A: The Lion and the Mouse and X Marks the Treasure were not on a device (the test store does not have them; unit tests cover them).
- [phone] Part A: the Worker download with the `X-Kept-Free` header was not exercised on a device.
- [phone] Part A: the Buy button of a kept book on a new phone was not pressed by the new check.
- (2026-12-31: PR #2816 merged on 2026-12-30, so the claim named here is gone; this is stale comment text, not a check, and is carried in `docs/plan/small-findings.md`.) [session] Part A, left for the PC: `BookSales.Kept.cs` (`IsKeptForRequest` and the `IsKeptAndSold` comment no longer describe the request-time answer) and `StoreFileProof.cs` (the `IsKeptRequest` comment still says "no proof") are claimed by open PR #2816's glob and were not edited; only their comments are stale.
- [phone] Part A, A6: `text-card-cut-lines` was not started (the PC lock was held). Run `run-flows.ps1 -App dino -Flow text-card-cut-lines` on the phone emulator.
- [phone] Part A, A6: `reel-prep`, `reel-lion` and `reel-pigs-read` were not started (the PC lock was held); A6 changed only comments in the first two and nothing in the third. Run them through `tools/emulator/record-reel.ps1`, `reel-prep` with `-PushFrom` a folder of the paid books' packages (fetched by `.github/scripts/fetch-shelf-packages.mjs <folder>`).
- [phone] Part A, A6: every A6 flow again after the free list changes (the owner's go, C3, in *Outstanding work* of `plan.md`); until then the `Free` record the hook writes is not what lets the download through. `full-shelf` downloads kept books through the store client without this hook and may need the same record then (not in A6's Touches, not changed).

#### Small review findings (not fixed)

- 20 lines, moved to docs/plan/small-findings.md (19 of parts A and B, and one for the stale comments in `BookSales.Kept.cs` named under *Not yet verified*). Two more lines were fixed by item A4 and not moved: `PRIVACY.md` now names `kept_free`, and `KeptFreeBooksTests.cs` ties the app's 4 ids to `worker/kept-free.ts`.
- 1 line (item A6), moved to docs/plan/small-findings.md
- 1 line (item A7), moved to docs/plan/small-findings.md
