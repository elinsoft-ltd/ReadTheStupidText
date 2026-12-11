### Slice 514 — Dino subscription: 14 other languages for the Microsoft add-ons and the Windows card check
**Product:** Dino

- 2026-12-10 plan cleanup check (owner-line cleanup): verdict close, no owner step left. Read live with the Store API credentials (`MS_STORE_*` in `D:\secrets\dinoreader\secrets.env`, GET only): `GET applications/9N9VHRLCZXN5/submissions/1152921505702585470` returns 404 (no such submission; the app has no pending submission, last published is 1152921505702664786), so the "UI-made in-progress submission" question is answered: there is none. Submission 2 of the add-ons: the Ingestion API refuses subscription add-ons (`inappproducts/9NQSJT497RH8` and `9MT0B184J9N3` return 400 "API does not support in-app-product type: Subscription"), but the public displaycatalog (DE and JP, read 2026-12-10) still lists 9NQSJT497RH8 with `LastModifiedDate` 2026-12-06T10:26Z, so the Submission 2 listings are live (as read 2026-12-08). The Windows card check waits on Slice 567 (purchase-trace file, planned), so it is a *Watch*, not an owner line (plan.md Watch for Slice 567 item 3).
- 2026-12-08: certification is no longer an open wait (see "Certification read live 2026-12-08" below).
- 2026-12-08 plan cleanup check: verdict close. Item 1 done and certified live; item 2 is only a device read on a Store-signed-in Windows install, so it is a *Not yet verified* line (kept below and in unverified.md), not slice work. Card-check code merged in #1675 (MERGED 2026-12-08T08:35Z).

*Planned 2026-12-05 by plan cleanup (moved out of the Watch line of Slice 454); not started. Parked 2026-12-06: the Partner Center listings are an owner step with no API route, and item 2 needs them first.*

**Touches:** `docs/store-listings/dino/subscription-listings.md`, Partner Center (owner step), Windows subscription card

Slice 454 created the two Microsoft subscription add-ons (9NQSJT497RH8 monthly, 9MT0B184J9N3 yearly); read live 2026-12-05 they are in the Store with one en-US listing.

*Park note (moved back to `planned` by the feedback loop of night 2026-12-06-0113, user answer 2026-11-01):* was parked: outside: Partner Center add-on listings in 14 languages are an owner step (no API route); item 2 (Windows card check) needs those listings first.

## Work
- [x] 1. Add the other 14 languages of `docs/store-listings/dino/subscription-listings.md` to both add-ons as Partner Center listings in one later submission (the Partner Center API has no subscription route; by hand, or in the owner's Chrome at the owner's ask).
- [x] 2. (closed 2026-12-08: the device read moved to *Not yet verified*; code in #1675) Check the Windows app's subscription card reads both add-ons (product ids in `BookAccess.cs`) on the Windows build; read it back from the app log.

## Done 2026-12-06 (owner's ask that turn: "do it now")
- Item 1: both add-ons (monthly 9NQSJT497RH8, yearly 9MT0B184J9N3) got all 16 non-English sections of `subscription-listings.md` in Partner Center, entered by hand through Chrome, as Submission 2 on each, read back "In certification" 2026-12-06. Locales used: ar-SA, zh-CN, da-DK, nl-NL, fi-FI, fr-FR, de-DE, ja-JP, nb-NO, fa-IR, pt-BR, pt-PT, ru-RU, es-419, es-ES, sv-SE. Submission 1 stays live until certification passes.
- Item 2 stays open: check the Windows card after certification.

## Certification read live 2026-12-08
- The public displaycatalog (`v7.0/products?bigIds=9NQSJT497RH8`, market DE lang de-DE and market JP lang ja-JP) returns the add-on title and description in German ("Alle Bücher") and Japanese ("すべての本"), `LastModifiedDate` 2026-12-06T10:26Z. So Submission 2 passed certification and the 14+ languages are live.
- Item 2 (Windows card check) could not run here: the desktop VM `rtst-desktop-test` has no network by design (`tools/desktop-vm/README.md` line 4). The card loads the add-ons through `StoreContext.GetAssociatedStoreProductsAsync` (`WindowsPurchases.cs:176`, which logs `product details: hresult=.. got=N priced=M` at line 188), and that needs a Store-signed-in install. No desktop-vm check covers the card. `BookAccess.cs` holds the app's own ids; the Store ids 9NQSJT497RH8 and 9MT0B184J9N3 are not in `src/`. Item 2 stays unticked.

## Not yet verified
- [owner] On a Store-installed Windows build signed in to the Store, with the reading language set to de or ja, open the subscription card and read the `product details:` line from the purchase trace: it must show `got=2` and the card text in that language.

## Review
Docs-only change: no code reviews apply.
