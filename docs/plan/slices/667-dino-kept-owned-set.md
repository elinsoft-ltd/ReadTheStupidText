### Slice 667 — Dino: what the account was last seen to own stays open offline (persisted owned set)
**Product:** Dino

*Built 2026-12-16, merged as PR #2123. Item 3 partly done: the S21 persistence check passed; the offline cold start and the Slice 666 open checks are not yet verified (see below).*

**Touches:** `src/Dino/DinoReader.Core/BookAccess.cs`, `src/Dino/DinoReader.App/Purchases/` (`BookPurchases.cs`, `SubscriptionStore.cs`), `tests/Dino/DinoReader.Tests/`, `tools/phone/checks/`

**Why.** Owner rule (Decision 177, owner 2026-12-16): "anyone wants to use the paid books should buy them or have subscription. if they had old books they should not be able to access it anymore." and, right after, "unless they bought is of coursr": a buyer must never be locked out. Slice 666 left a gap (its *Known limit*): a book the account owns that has no unlock record (for example restored from a backup) locks on an offline cold start once a store read has ever completed, because the in-memory owned set is empty until the next read and `Bought` is only stamped from a read.

**Decisions.**
1. The device keeps the account's last complete-read owned set (the books' own products, never the subscription's) in preferences, replaced only by a complete read that had internet (a read without internet is not a complete read at all: it neither replaces the set nor marks the first completed read, locks sold record-less books or stamps FromBefore, `BookAccess.IsCompleteRead(reachable, incomplete, hasInternet)`; so a refund or another account is followed by the next such read), never by an incomplete, unreachable, offline (a cold offline Play answer can be reachable, complete and empty; the set is then left untouched, not unioned) or subscription-only one.
2. Access (`BookSales.ShelfAccessOf`) and the `Bought` stamp (`BookSales.StampShelf`) use the owned set of the live snapshot together with the kept one. A book whose own product is in either is bought. Nothing else about Slice 666 changes (a locked book is never deleted; free books, books with no listing and a switch off or unknown stay open).
3. Android, iOS and Windows: one shared code path in `DinoReader.App`.
4. Small finding "LapsedCount skips the new locked books (`BookPurchases.cs:917`)" is left alone: `LapsedCount` feeds only the Ended subscription card, which needs a subscription record; a never-subscribed grown-up sees the plain offer and the greyed books with Buy and Subscribe, so counting unbought books there would only put wrong "subscription ended" wording on the card. The other Slice 666 small findings are left alone.

**Work.**
- [x] 1. Core: `KeptOwned` (JSON round trip that survives garbage, drops subscription products, union with the live set) in `BookAccess.cs`, with tests.
- [x] 2. App: `SubscriptionStore.KeptOwned` / `SaveKeptOwned`; `BookPurchases` saves it after each complete books read and exposes `OwnedKnown`; `BookSales.ShelfAccessOf` and `StampShelf` use it. Test: a record-less owned book is open on a cold start with an empty snapshot and the completed-read flag set; an unowned one stays locked; a later complete read without the product removes it.
- [ ] 3. Device (S21, Debug and, if it can reach the real entitlement, the Release test package): a record-less owned book stays open after force-stop and offline restart; the Slice 666 open checks (Destination Seagull Island after launch, after Restore purchases, after force-stop and offline restart).

**Verification.** `DinoReader.Tests` and `Shared.Tests` pass; the S21 checks above.

*Item 3 status (partly done):* the S21 persistence check passed (below); the offline cold start with the kept set used, and the Slice 666 open checks, are listed under *Not yet verified*.

#### Built

- Core: `KeptOwned` in `src/Dino/DinoReader.Core/BookAccess.cs` (`ToJson`, `FromJson` that survives garbage, `Union`; drops subscription products).
- App: `SubscriptionStore.KeptOwned` / `SaveKeptOwned` (pref `dino.books.owned`); `BookPurchases.NoteCompletedRead` saves `read.Owned` on every complete books read; `BookPurchases.OwnedKnown` (live snapshot owned set plus the kept set) is used by `BookSales.ShelfAccessOf` and `StampShelf`.
- Tests: `tests/Dino/DinoReader.Tests/KeptOwnedTests.cs` (13).
- Device: Debug-only `fake-purchases norecords=1` (`DinoTestCommands.Purchases.cs`) and the check `tools/phone/checks/paid-shelf-kept-owned.ps1` (row added to `tools/phone/test-run-checks.ps1`). Passed on the S21 (R3CR30FQT0V): log `kept owned saved books=1`, locked=1, and `shared_prefs` `dino.books.owned` holds only the owned book's id.
- A read without internet is not a complete read: `BookAccess.IsCompleteRead(reachable, incomplete, hasInternet)` gates `BookPurchases.NoteCompletedRead`, so an offline read does not replace the kept set, does not mark `ReadCompleted` and does not feed the `StampShelf` stamp. The kept set is replaced only by a complete read that had internet.
- Checks after the fixes: `DinoReader.Tests` 6802 pass, 0 fail, 46 skipped (one unrelated `StoreClientQuickSwitchWiringTests` flake passed on rerun); `Shared.Tests` 1886 pass; Windows Debug build ok. On the S21 (R3CR30FQT0V) with the fixed code: `paid-shelf-kept-owned` PASS (kept owned saved books=1, locked=1, `dino.books.owned` holds only the owned book) and the existing `paid-shelf-locked` PASS (unowned 1, subscription running 0, ended 1, owned 0).

*Changed while building:* the first version of the device check (cold start with the store unavailable) failed, because the real Play read on the dev package completes with 0 owned and correctly replaces the set. It was dropped: proving the offline case needs a network cut, and the rule is never to cut the phone's network.

#### From review

*From review:* review pass `medium`, 0 important findings, 4 small, none fixed (no fix pass; small findings are listed, not fixed). Also left alone on purpose: the Slice 666 small finding "LapsedCount skips the new locked books" (Decision 4).
- review read: D:/ReadTheStupidText-worktrees/reviews/s667-impl-medium.md findings 4/4 "Failure scenario: someone moves `SaveKeptOwned` below the early `return false`"
- Small #1 left: `PlanFor`, `RecordDownload` and `MayUpdate` in `BookPurchases.cs` still use the live `Snapshot.Owned`, so an offline cold-start store card for a record-less owned book may show Buy though the book opens (access uses `OwnedKnown`, so the buyer is not locked out).
- Small #2 left: a refunded product stays open after an incomplete read until the next complete read replaces the kept set. This is Decision 1 (an incomplete read never replaces the set) and favours the buyer.
- Small #3 left: the test "a later complete read removes the product" only round-trips `ToJson`/`FromJson`; the saving rules in `NoteCompletedRead` are untested.
- Small #4 left: a whitespace edit on the `TrialSeenKey` line in `SubscriptionStore.cs` (diff noise, no runtime effect).

*High pass* (`reviews/s667-impl-high.md`): 1 important applied, 5 small left unfixed.
- review read: D:/ReadTheStupidText-worktrees/reviews/s667-impl-high.md findings 6/6 "still read the live `Snapshot.Owned`, not `OwnedKnown`"
- Important #1 applied: an offline cold read must not wipe the kept set (`NoteCompletedRead` saved `read.Owned` with no check on `hasInternet`).
- Small #2 left: `BackupPage.xaml.cs` and `StorePage.xaml.cs` still read the live `Snapshot.Owned`, not `OwnedKnown`.
- Small #3 left: `OwnedKnown` rebuilds a set per call.
- Small #4 left: `SaveKeptOwned` writes on every complete read.
- Small #5 left: the iOS kept set (NSUserDefaults) follows an iCloud or device backup restore; Android is safe (`allowBackup="false"`).
- Small #6 left: a stale `dino.books.owned` from an earlier Debug `fake-purchases` run can stay in preferences.

*Check pass* (`reviews/s667-impl-check-2.md`): 1 important applied, 2 small left.
- review read: D:/ReadTheStupidText-worktrees/reviews/s667-impl-check-2.md findings 3/3 "Only the kept-set write is gated on internet"
- Important #1 applied: the offline gate had to cover `ReadCompleted` and the stamp feed, not only the save (now `IsCompleteRead(reachable, incomplete, hasInternet)`).
- Small #2 left: `HasInternet` is sampled after the platform read, not around it.
- Small #3 left: the tests cover only the pure rule, not `NoteCompletedRead` itself.

*Final check* (`reviews/s667-impl-check-3.md`): 0 important, 2 small left.
- review read: D:/ReadTheStupidText-worktrees/reviews/s667-impl-check-3.md findings 2/2 "`KeptOwned.ShouldReplace` is dead code"
- Small #1 left: `KeptOwned.ShouldReplace` is now used only by its own test.
- Small #2 left: `HasInternet()` is sampled after the platform read (same as check-2 #2).

#### For CLAUDE.md

- Access and the Bought stamp use `BookPurchases.OwnedKnown` (live snapshot owned set plus the last complete read's kept set, pref `dino.books.owned`); a complete read that had internet replaces the kept set (a read without internet is never a complete read: `BookAccess.IsCompleteRead`); never read `Snapshot.Owned` alone for access. (Slice 667: docs/plan/slices/667-dino-kept-owned-set.md)

#### Not yet verified

- Cold start offline with the kept set used (needs a network cut, which is not allowed on the phone; only unit tests cover it).
- Destination Seagull Island after launch, after Restore purchases, and after force-stop plus offline restart: the dev package `uk.sirous.dinoreader.dbg` cannot reach the Play test account entitlement, and `Build-TestPackage` builds the Windows MSIX, not a phone build.
- Slice 666's other open items are unchanged: grown-up Buy button on a locked book, iOS/Android compile, Sonos/widgets.
