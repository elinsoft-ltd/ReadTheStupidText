### Slice 793 — Dino: new books are sold only through Dino Plus

**Product:** Dino

*In progress (2026-12-31): part C built, not merged; parts A and B are built by other sessions on other branches.*

**Untried:** none

**Analytics:** `dino_plus_opened` gains the book it was opened from; `purchase` gains the book the subscription was started from; page opens are already `book_page_opened` with `book_offer_state` = `plus_only` (no new event).

**Touches:** `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/store-products.mjs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `site/dino/index.html` (under 20 lines)

Owner, 2026-12-31: "change the skill. I dont want to send the books to be sold separately on apple, google and microsoft. all the new books will only be available on subscription account. so we dont need to request them when approving the books and wait for them to be approved by apple, google and microsoft before we publish the books." Then "agree with all" to:

1. It covers the five finished books held for Apple (ant-and-grasshopper, fox-and-crow, north-wind-and-sun, emperors-new-clothes, man-boy-and-donkey), the three being made (crow-and-pitcher, boy-who-cried-wolf, fisherman-and-his-wife) and every later book.
2. Books already on sale one by one stay on sale; buyers keep them.
3. The five are published now, without waiting for the next app version (the released app says "This book cannot be bought right now" beside the Dino Plus button; accepted).
4. Analytics per book: opens of a subscription-only book's page, taps on Dino Plus there, subscriptions started from it.

Also agreed: the product step and the wait leave the skill and the jobs; products already made for these eight stay unused in the stores (no store console change) and the app shows no buy button for them; site and in-app copy that says books can be bought one by one says "some books"; store descriptions are drafted only, never pushed; the print app cannot sell these books.

**Decision (session, 2026-12-31): an explicit list of the books that have their own product, not a marker in `book.json`.** A new file lists the stems of the 23 books on the live list today (the free four too: their live entry carries a product id, which someone may own). A book in the list keeps `productId`; every other book has none. So a new book needs nothing in its `book.json` and nobody can make a product by forgetting a marker; the list is never added to. No book content changes, so no content-store pull request.

**A. Publishing, jobs and skill texts**
**Touches, part A:** `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/books-sold-one-by-one.mjs` (new) (under 40 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `.github/scripts/store-products.mjs` (over 20 lines), `.github/scripts/store-products.test.mjs` (over 20 lines), `.github/scripts/book-store-ready.mjs` (under 20 lines), `.github/scripts/book-store-ready.test.mjs` (under 20 lines), `.github/scripts/ship-targets.test.mjs` (under 20 lines), `.github/scripts/store-writes-list.test.mjs` (under 20 lines), `.claude/store-writes.json` (under 20 lines), `.github/workflows/dino-store.yml` (over 20 lines), `.github/workflows/dino-book-store-products.yml` (over 20 lines), `.claude/skills/create-dino-story/SKILL.md` (over 20 lines), `.claude/skills/create-dino-story/store-products-by-hand.md` (over 20 lines), `book-plan.md` (under 20 lines), `.github/CLAUDE.md` (under 20 lines), `CLAUDE.md` (under 20 lines), `.claude/test-map.json` (under 20 lines)
**Waits for:** none

- [ ] **A1.** A paid book that is not in the list gets no `productId` in its built `meta.json`, whatever its `book.json` says; a listed book's `meta.json` is byte-identical to before. `refuseSharedProductIds`, `--verify` and the previews work with no id.
- [ ] **A2.** The wait goes: `holdUnsellable`, `saleContentOf`, `--require-sale-products` / `REQUIRE_SALE_PRODUCTS` and the store keys in `dino-store.yml` are removed; the list file is in the workflow's `paths`.
- [ ] **A3.** The product step goes: `dino-book-store-products.yml` is deleted with its `.claude/store-writes.json` entry, `--from-book-plan` leaves `store-products.mjs`, and `store-products.mjs` / `book-store-ready.mjs` treat an unlisted book as "subscription only, no product" (never creating one, `--book` exits 0).
- [ ] **A4.** `create-dino-story` (states and 7b), `store-products-by-hand.md`, the `book-plan.md` rules and `.github/CLAUDE.md` say new books are Dino Plus only: no product, no wait.
- [ ] **A5.** After the merge, the `dino-store.yml` run succeeds and https://dinoreader.sirous.uk/api/stories lists the five with no `productId`, the 23 older books with theirs unchanged.

**B. App and analytics**
**Touches, part B:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfLockRules.cs` (under 20 lines), `src/Dino/DinoReader.Core/BookAccess.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/StoryTile.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/` (whole folder: the two Plus routes) (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/` (whole folder: every language) (over 20 lines), `docs/analytics/events.md` (under 20 lines), `tests/Dino/` (whole folder: tests of the above) (over 20 lines)
**Waits for:** none

- [ ] **B1.** A paid book with no buy product is not a missing price: no `store:prices_missing`, no price retry because of it.
- [ ] **B2.** A locked shelf book with no buy product shows no "Buy this book" button (it offers what a Dino Plus only book offers); nothing records a failed purchase for it.
- [ ] **B3.** `Sub_EndedBody_*` and `Sub_BannerBody_*` in every language say that some books can be bought, not every one.
- [ ] **B4.** `dino_plus_opened` carries the book when opened from a book page (preview end included), and `purchase` of a subscription carries that book; each with its test; the catalogue says so.

**C. Site and store text drafts**
**Touches, part C:** `site/dino/index.html` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `site/dino/books.html` (under 20 lines), `worker/catalogue.test.mjs` (under 20 lines), `docs/store-listings/dino/` (whole folder: drafts) (under 20 lines), `.claude/skills/store-listing/SKILL.md` (under 20 lines)
**Waits for:** none

- [x] **C1.** `index.html` and `privacy.html` say "some books" are sold one by one; `books.html` shows Dino Plus, not a price, for a paid book with no `productId`.
- [x] **C2.** The Play, Microsoft and App Store descriptions have the same wording drafted in the repo. Nothing is pushed to a store, and no pipeline may push the draft on its own.
- [ ] **C3.** Left, not done: `worker/CLAUDE.md:10-11` (Slice 737) says a change to `site/dino/privacy.html` also updates `src/pages/dino/privacy.astro` in `elinsoft-ltd/elinsoft-site` in the same slice. Read 2026-12-31 on that repo's default branch: lines 49 and 75 of that file still say the rest, or every other book, costs $0.99, and a PR search for "793" there found none. `privacy-in-step.yml` goes red after the merge while the two differ.

*Changed while building (part C):*

- The store text draft is a new file, `docs/store-listings/dino/draft-793-some-books.md` (English only, nothing pushed), not an edit of the listing files, because every Dino release sends the language files to a store (`store-submit.yml`).
- `.claude/skills/store-listing/SKILL.md` (payment line) and the meta descriptions of `books.html` and `privacy.html` were updated too, both from review; `worker/catalogue.test.mjs` covers the Dino Plus label.

**Verification:** `node .github/scripts/test-map.mjs run`; for A the live read in A5; for B the Dino and shared tests.

#### From review (part C)

review read: `reviews/s793c-medium.md` findings 3/3 "If the draft is pasted as it stands, the reassurance disappears without anyone having decided that."

- Applied #2 (`reviews/s793c-medium.md`, fixer report): the store-listing skill's payment line now uses the drafted "some books" wording.
- Applied #3 (`reviews/s793c-medium.md`, fixer report): the meta descriptions of `books.html` and `privacy.html` name Dino Plus.
- Skipped #1 (`reviews/s793c-medium.md`): "which the current STORIES AND PRICES paragraphs in microsoft.md and appstore.md end with" (the draft drops the sentence Stories you already have stay on your device.) - small, not promoted: the coordinator said not to fix it in this PR.

#### Small review findings (not fixed)

- docs/store-listings/dino/draft-793-some-books.md:11 the drafted Microsoft (line 11) and App Store (line 21) paragraphs leave out the sentence Stories you already have stay on your device. (reviews/s793c-medium.md #1)

#### For CLAUDE.md

- `worker/CLAUDE.md`: Dino site and store text say only **some** books are sold one by one; new books open only with Dino Plus. `site/dino/books.html` shows Dino Plus, not a price, for a paid book with no `productId`. (Slice 793: docs/plan/slices/793-dino-new-books-are-dino-plus-only.md)

#### Not yet verified

- [chrome] After the merge and the Workers Builds deploy, https://dino.elinsoft.co.uk/ and https://dino.elinsoft.co.uk/privacy show the "some books" wording.
- [chrome] Once part A has published a book with no `productId`, https://dino.elinsoft.co.uk/books shows Dino Plus for it and a price for the books that keep their product.
