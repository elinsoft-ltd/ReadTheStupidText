# A book's store products by hand (create-dino-story step 7b)

**Only for a book on the closed list `.github/scripts/books-sold-one-by-one.mjs`** (the 23 books sold one by one before 2026-12-31), when its product needs a rerun or a repair. A new book is Dino Plus only and gets no product
(owner, 2026-12-31; Slice 793): for one the command below prints `subscription only, no product`, makes nothing and exits 0. Never add a book to the list to get past that.

- `node .github/scripts/store-products-local.mjs --apply --book <stem>` (Slice 411), where `<stem>` is the book's folder name under `content/dino/`, for example `node .github/scripts/store-products-local.mjs --apply --book ali-baba` (`ali_baba` is accepted too). The run asks each store first, so it is also the check: a rerun is safe, and a dry run (no `--apply`) only prints the plan, it does not read the stores. It loads the
  keys from `D:/secrets` itself without printing them, and creates the book's product in Play (one-time product, activated),
  App Store Connect (non-consumable, listing, price) and Partner Center (add-on with price `Tier1012` = USD 0.99, en-us listing,
  committed). `--book` never touches the subscription products. Existing products are left alone, a half-made one is completed.
  Its id is `uk.sirous.dinoreader.book.<stem>` unless `book.json` names one. A Microsoft `409` on the PUT means someone edited the
  pending submission in Partner Center: delete it there, rerun.
  Microsoft will not list add-ons since the subscription add-ons exist (Slice 492), so the run works without the list: it copies
  the submission fields from `MICROSOFT_TEMPLATE_ADDON_ID` (default `9P7HG6S98TVG`, Goldilocks) and takes the Store id from the
  create answer. When an add-on already exists or the create gave no id, the run stops with the add-ons page
  ([Partner Center, Dino add-ons](https://partner.microsoft.com/en-us/dashboard/products/9N9VHRLCZXN5/addons)); the Store id is the
  last part of the add-on's link there. Rerun with `MICROSOFT_ADDON_IDS='{"<productId>":"<Store id>"}'` to finish it, and pass the
  same variable to `--check-prices`.
  A live add-on's Store id can also be read without Partner Center from the public add-on list
  `https://storeedgefd.dsx.mp.microsoft.com/v9.0/products/9N9VHRLCZXN5/addons?market=US&locale=en-us&deviceFamily=Windows.Desktop`
  (paged with `skipItems`).
- Read it back: the run prints each store's outcome and, for Microsoft, the add-on's Store id and its displaycatalog address;
  Play's `oneTimeProducts` list shows the product with an `ACTIVE` buy option.
- App Store: a product that is not approved yet gets its review screenshot and is submitted with the next app version
  ([App Store Connect, Dino](https://appstoreconnect.apple.com/apps/6825053435)); the only step left by hand.
- Microsoft certification takes hours: the next day run `node .github/scripts/store-products-local.mjs --check-prices`, which reads
  every book's live price from the public catalog and fails on anything but USD 0.99
  ([Partner Center, Dino `9N9VHRLCZXN5`](https://partner.microsoft.com/en-us/dashboard/products/9N9VHRLCZXN5/overview) if it reports a problem).
