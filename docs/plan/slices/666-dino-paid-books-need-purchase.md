### Slice 666 — Dino: while paid books are on, a sold book opens only if it is bought or the subscription runs
**Product:** Dino

*Built 2026-12-16, work items 1-4 done, item 5 partly (S21 checks passed, the Play-account and other-platform checks are under Not yet verified); merged as PR #2122 (c782c5a57); box 5 stays open.*

*Plan-cleanup check 2026-12-18: verdict close. PR #2122 MERGED 2026-12-16T23:02Z; `LockedUnbought` and `StampFromRead` are on origin/main. Items 1-4 done. Item 5's remaining device checks are unverified checks (rule 6) and stay in `unverified.md`; they do not hold the slice. The "Known limit" (a persisted owned set for an offline cold start after a backup restore) is not this slice's promised work: already covered by Slice 667 (built, #2123, in slices-done).*

**Touches:** `src/Dino/DinoReader.Core/BookAccess.cs`, `src/Dino/DinoReader.Core/SubscriptionAccess.cs`, `src/Dino/DinoReader.App/Purchases/` (`BookPurchases.cs`, `SubscriptionStore.cs`), `src/Dino/DinoReader.App/BackupPage.xaml.cs`, the shelf and open paths that already ask `BookSales.IsLapsed` (`GalleryPage.xaml.cs`, `StoryActions.cs`, `PlaylistsTab.cs`, `StoryTile.cs`), the locked-tile strings, `tests/Dino/DinoReader.Tests/`, `tools/phone/checks/`

**Why.** Owner, 2026-12-16: "anyone wants to use the paid books should buy them or have subscription. if they had old books they should not be able to access it anymore." and, right after: "unless they bought is of coursr" (unless they bought it). Today a sold book that was already on the shelf before the paid-books switch (Slice 346 "kept from before") opens for free forever: `BookAccess.StateOf` makes it `KeptFromBefore` (card says "Downloaded"), and `BookAccess.ShelfAccessOf` locks only a book whose record says the subscription alone opened it (no record, `FromBefore`, `Free` or `Bought` is never locked). `paidBooks.enabled` is true live (read 2026-12-16), so people hold paid books they never bought.

**Decisions (owner, 2026-12-16, quoted above; they replace the Slice 346 and Slice 384 "nothing on the shelf is ever taken away or locked" rule, Decision 177).**
1. While `paidBooks.enabled` is on, a book the listing sells (`Sale == Paid`) opens only when it is bought (its own product owned, or a `Bought` record written when a store read proved it) or the subscription runs. Everything else on the shelf stays open: free books, a book with no listing (an imported or own book), and every book when the switch is off or unknown.
2. A sold, unbought, unsubscribed book on the shelf is shown locked, the same way a lapsed subscription book is today (grown-ups see it greyed with the Buy price and Subscribe, the child never sees it). It is **not deleted from disk**: buying it or subscribing opens it at once with no new download. (Decided by this plan; the owner said "should not be able to access it", not "delete it".)
3. Applies to books whose record is `FromBefore`, `Free` (a book downloaded while its listing was still free) or missing, as well as `Subscription`. A `Bought` record stays readable for good.
4. **A buyer is never locked out.** Every successful store read writes a `Bought` record for each shelf book the account owns by its own product (even when it had no record or a `FromBefore`/`Free` one), so a buyer stays open offline and at the next launch before the first read. Restore purchases (all three stores) re-reads ownership and does the same. A sold shelf book with no record stays readable only until a store read has completed once on the device (then it is stamped `Bought` or `FromBefore`), so a family that updates and starts offline is not locked by a read that never ran.
5. Backup restore follows the same rule: a sold book the account lacks is only listed in "books to get back" (already so, `LegacyBookChoice` -> `ListOnly`); a book restored from a file never makes a sold unbought book open.
6. No server or live-config change; the live `minVersion` is already above 1.124.0. Android, iOS and Windows behave the same (the code is shared in `DinoReader.App`).

**Work.**
- [x] 1. Core: a new `BookAccess.ShelfAccessOf(paidBooksOn, sold, recorded, boughtNow, subscriptionGrants)` per Decisions 1-4 (keep the old overload's callers working or replace them), a locked state for "sold, never subscribed" that reuses `ShelfAccess.LockedByLapse` or a new `LockedUnbought` (the banner and pills must not say "your subscription ended" for a book that never had one; reuse existing strings, add new ones in every language only if none fits); `UpgradeUnlock`/`BookUnlockRecords.Merge` let `Bought` replace `FromBefore` and `Free`; `StateOf`/`Plan` show a locked unowned shelf book as Buy/Subscribe, never "Downloaded".
- [x] 2. App: `BookPurchases.ShelfAccessOf`/`IsLapsed` feed the listing's sold flag (`StoreClient.ListedItem`, which keeps the saved listing offline) and the snapshot's owned set; after each completed read (and after Restore) stamp the shelf's sold books `Bought` or `FromBefore` (`SubscriptionStore`), only for books actually on the shelf. Check every open path (tile tap, continue reading, playlists, search, deep links, Sonos/speaker, widgets) goes through the same check.
- [x] 3. Backup: restore keeps `LegacyBookChoice`; confirm no path installs a sold unowned book's file open, and a restored shelf stamps nothing as `Bought`.
- [x] 4. Tests (`tests/Dino/DinoReader.Tests/`, `BookAccessTests`, `SubscriptionAccessTests`): every state of the table (free; sold + Bought; sold + owned now with no record; sold + FromBefore unowned = locked; sold + Free record = locked; sold + no record before first read = open, after = locked; sold + subscription grants = open, lapsed = locked; switch off or unknown = open; no listing = open), the stamp-on-read rule, buying a locked book unlocks without a download, and restore purchases unlocking a real buyer.
- [x] 5. (closed 2026-12-18 by plan-cleanup: the S21 locked-shelf flow passed; the rest is unverified, not slice work; the S21 flow passed; the Seagull ownership and offline checks are under Not yet verified) Device (S21, Play test account): the account owns Destination Seagull Island, it is open after launch and after Restore purchases, also with the network off after one read; an unowned paid book set up as "kept from before" (a debug hook or the test listing) shows locked with Buy, and opens after a test purchase or the subscription. iOS and Windows: the same checks through their own harnesses where they exist; what is not reached goes to *Not yet verified*.

**Verification.** Unit tests green; the S21 check above; `Shared.Tests` and `DinoReader.Tests` suites pass.

**Built.**
- `BookAccess.ShelfAccessOf(..., readCompleted)` in `src/Dino/DinoReader.Core/BookAccess.cs` and the new `ShelfAccess.LockedUnbought` state (no "subscription ended" wording for a book that never had one). A sold book with no record, `FromBefore` or `Free` stays open until a store read has completed, then locks unless bought or subscribed.
- `BookUnlockRecords.Stamp` / `StampFromRead` (`SubscriptionAccess.cs`, `SubscriptionStore.cs`): after a completed read the shelf's sold books are stamped `Bought` (owned) or `FromBefore`; `Bought` replaces `FromBefore` and `Free`.
- `BookPurchases.ShelfAccessOf` feeds the shelf and every open path (`StoryActions.cs`, `StoryTile.cs`, `PlaylistsTab.cs`, `GalleryPage.xaml.cs`).
- Strings: `AppResources.PaidShelf.cs` and `Features/PaidShelf.*.resx`, 5 keys in 14 languages.
- Test hooks: the debug hook `fake-purchases` takes `kept=`; `tools/phone/checks/paid-shelf-locked.ps1` starts from the `reset-dev-app` clear (a clean-start guard was added after the first run was flaky, locked=2; not rerun since).
- Checks: `DinoReader.Tests` 6785 pass, `Shared.Tests` 1887 pass, Windows Debug build 0 errors. S21 (R3CR30FQT0V): `paid-shelf-locked` passed on the rerun (locked; open with the subscription; locked after it ended; open when owned; hidden from the child, shown=18 of 20); open-book of a free-ish book opened.
- After the final-state review fixes (hook cache clear; `_readCompletedThisSession` follows the latest read only), S21 `paid-shelf-locked` passed twice in a row from a clean start (locked=1, subscription 0, ended 1, owned 0), which also covers the earlier flaky locked=2 run.

**Changed while building:** none from the plan beyond the review fixes below.

**Known limit.** An owned book with no record, restored from a backup, locks on an offline cold start once a read has ever completed on the device; fixing it needs a persisted owned set (not built).

## Review

Findings files: `D:/ReadTheStupidText-worktrees/reviews/s666-impl-high.md` (high pass) and `D:/ReadTheStupidText-worktrees/reviews/s666-impl-check.md` (medium check pass over the fixes).

#### From review
- review read: `reviews/s666-impl-high.md` findings 7/7 "a buyer whose record is FromBefore or Free is locked on a cold start before the first read"
- review read: `reviews/s666-impl-check.md` findings 5/5 "the Bought stamp for an old-build buyer depends on a shelf rebuild that does not happen"
- High #1 (important) applied: a no-record, `FromBefore` or `Free` sold book stays readable until the first completed read (`readCompleted`).
- High #2 (important) applied: `StampShelf` no longer writes `FromBefore` from a stale or empty snapshot.
- Check #1 (important) applied: `GalleryPage.OnPurchasesChanged` stamps `Bought` on every completed read, not only on a shelf rebuild.
- Skipped #3 (`reviews/s666-impl-high.md`): "counts only Subscription-record books" - small finding, listed and not fixed (run-wave Triage: small findings are listed, not fixed); `LapsedCount` skips `LockedUnbought` books at `BookPurchases.cs:917`, so the Store/Settings subscription card shows 0 locked for a never-subscribed user.
- Skipped #4 (`reviews/s666-impl-high.md`): "costly (listing lookup, Subscription lock, snapshot copy)" - small, listed and not fixed; `ShelfAccessOf` cost per shelf build.
- Skipped #5 (`reviews/s666-impl-high.md`): "no Changed fires when the listing arrives" - small, listed and not fixed; with the listing not loaded every sold book reads open (fails open for buyers) and the shelf has no rebuild on arrival.
- Skipped #6 (`reviews/s666-impl-high.md`): "the comment says StampShelf" - small, listed and not fixed; the comment at `GalleryPage.xaml.cs:972` is wrong (stamping `Bought` can unlock a book).
- Skipped #7 (`reviews/s666-impl-high.md`): "lost the space in `TrialSeenKey =`" - small, listed and not fixed; formatting only, `SubscriptionStore.cs:15`.
- Skipped #2 (`reviews/s666-impl-check.md`): "Incomplete later read still replaces the snapshot" - small, listed and not fixed; a transient lock repaired by the next complete read.
- Skipped #3 (`reviews/s666-impl-check.md`): "no test for a cold start with the persisted flag true" - small, listed and not fixed; the cold-start test is missing.
- Skipped #4 (`reviews/s666-impl-check.md`): "lost the space before" - small, listed and not fixed; same formatting line as high #7.
- Skipped #5 (`reviews/s666-impl-check.md`): "reads listing, snapshot and record separately" - small, listed and not fixed; the reads are not atomic, at most one rebuild shows a stale lock.

Final-state pass (medium, files changed after the two reviews above): `D:/ReadTheStupidText-worktrees/reviews/s666-impl-final.md` (2 important, 4 small) and its check pass over the fixes `D:/ReadTheStupidText-worktrees/reviews/s666-impl-final2.md` (0 important, 5 small).
- review read: `reviews/s666-impl-final.md` findings 6/6 "ClearUnlocksForTest persists an empty dictionary but leaves the in-memory cache"
- review read: `reviews/s666-impl-final2.md` findings 5/5 "tests cover the pure functions only"
- Final #1 (important) applied: `SubscriptionStore.ClearUnlocksForTest` now replaces the cache `_unlocks` and persists it, so `fake-purchases kept=` clears a running process (hook cache clear).
- Final #2 (important) applied: `_readCompletedThisSession` now follows the latest books read only (an incomplete, unreachable or thrown read switches it off), and `FromBefore` is stamped only from a latest complete read; `Bought` still stamps from any proven-owned id. The second pass (final2) confirmed both fixes closed.
- Skipped #3 (`reviews/s666-impl-final.md`): "nothing exercises the in-process flag" - small, listed and not fixed; the tests cover the pure Core functions only (MAUI Preferences-bound code has no unit test).
- Skipped #4 (`reviews/s666-impl-final.md`): "Resolve the ids first, then clear and set." - small, listed and not fixed; Debug hook only.
- Skipped #5 (`reviews/s666-impl-final.md`): "lost the space before" - small, listed and not fixed; the same formatting line as high #7.
- Skipped #6 (`reviews/s666-impl-final.md`): "preference reads and a JSON write on the main thread" - small, listed and not fixed; cheap, noted only.
- Skipped #1 (`reviews/s666-impl-final2.md`): "clears `_readCompletedThisSession` even for a subscription-only read that threw" - small, listed and not fixed; effect is a delayed FromBefore stamp, nothing locked wrongly.
- Skipped #2 (`reviews/s666-impl-final2.md`): "reads `Snapshot.Owned` and the flag separately" - small, listed and not fixed; a tiny window that self-heals on the next stamp.
- Skipped #3 (`reviews/s666-impl-final2.md`): "doc comment typo" - small, listed and not fixed; wording only.
- Skipped #4 (`reviews/s666-impl-final2.md`): "a pure pass-through to Stamp" - small, listed and not fixed; `StampFromRead` kept as a named wrapper.
- Skipped #5 (`reviews/s666-impl-final2.md`): "nothing runs BookPurchases through good read" - small, listed and not fixed; a BookPurchases test with a fake platform is not written.

#### For CLAUDE.md
- While `paidBooks.enabled` is on, a sold book (`Sale == Paid`) opens only when bought or the subscription runs; free books, books with no listing, and switch off or unknown stay open. Access comes only from `BookAccess.ShelfAccessOf` (`src/Dino/DinoReader.Core/BookAccess.cs`) through `BookPurchases.ShelfAccessOf`; never open a sold book by a path that skips it. A locked book is never deleted from disk. A no-record, `FromBefore` or `Free` sold book stays open until a store read has completed, and `Bought` stamps are written where a read lands (`GalleryPage.OnPurchasesChanged`), not only from a shelf rebuild. (Slice 666: docs/plan/slices/666-dino-paid-books-need-purchase.md)

#### Not yet verified
- Seagull ownership after launch and after Restore purchases on the Play test account (the debug package cannot reach it).
- Read, then cold restart offline: the buyer stays open (the `GalleryPage.OnPurchasesChanged` stamp).
- The grown-up Buy button on a locked book.
- Android and iOS targets were not compiled here; no iOS or Windows device run.
- Sonos and widgets have no local open path (not checked).
- Release `Build-TestPackage` not run.
- Read, force-stop, then offline restart keeps a buyer open: there is no Debug hook that completes a read and a persisted offline state, so it was not run.
- The hook cache clear (`SubscriptionStore.ClearUnlocksForTest`) and the in-process `_readCompletedThisSession` flag have no unit test (MAUI Preferences-bound); only the S21 check ran them.
