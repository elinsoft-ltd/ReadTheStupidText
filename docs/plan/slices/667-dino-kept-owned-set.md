### Slice 667 — Dino: what the account was last seen to own stays open offline (persisted owned set)
**Product:** Dino

*Planned 2026-12-16.*

**Touches:** `src/Dino/DinoReader.Core/BookAccess.cs`, `src/Dino/DinoReader.App/Purchases/` (`BookPurchases.cs`, `SubscriptionStore.cs`), `tests/Dino/DinoReader.Tests/`, `tools/phone/checks/`

**Why.** Owner rule (Decision 177, owner 2026-12-16): "anyone wants to use the paid books should buy them or have subscription. if they had old books they should not be able to access it anymore." and, right after, "unless they bought is of coursr": a buyer must never be locked out. Slice 666 left a gap (its *Known limit*): a book the account owns that has no unlock record (for example restored from a backup) locks on an offline cold start once a store read has ever completed, because the in-memory owned set is empty until the next read and `Bought` is only stamped from a read.

**Decisions.**
1. The device keeps the account's last complete-read owned set (the books' own products, never the subscription's) in preferences, replaced by every complete read (so a refund or another account is followed by the next complete read), never by an incomplete, unreachable or subscription-only one.
2. Access (`BookSales.ShelfAccessOf`) and the `Bought` stamp (`BookSales.StampShelf`) use the owned set of the live snapshot together with the kept one. A book whose own product is in either is bought. Nothing else about Slice 666 changes (a locked book is never deleted; free books, books with no listing and a switch off or unknown stay open).
3. Android, iOS and Windows: one shared code path in `DinoReader.App`.
4. Small finding "LapsedCount skips the new locked books (`BookPurchases.cs:917`)" is left alone: `LapsedCount` feeds only the Ended subscription card, which needs a subscription record; a never-subscribed grown-up sees the plain offer and the greyed books with Buy and Subscribe, so counting unbought books there would only put wrong "subscription ended" wording on the card. The other Slice 666 small findings are left alone.

**Work.**
- [ ] 1. Core: `KeptOwned` (JSON round trip that survives garbage, drops subscription products, union with the live set) in `BookAccess.cs`, with tests.
- [ ] 2. App: `SubscriptionStore.KeptOwned` / `SaveKeptOwned`; `BookPurchases` saves it after each complete books read and exposes `OwnedKnown`; `BookSales.ShelfAccessOf` and `StampShelf` use it. Test: a record-less owned book is open on a cold start with an empty snapshot and the completed-read flag set; an unowned one stays locked; a later complete read without the product removes it.
- [ ] 3. Device (S21, Debug and, if it can reach the real entitlement, the Release test package): a record-less owned book stays open after force-stop and offline restart; the Slice 666 open checks (Destination Seagull Island after launch, after Restore purchases, after force-stop and offline restart).

**Verification.** `DinoReader.Tests` and `Shared.Tests` pass; the S21 checks above.
