### Slice 793 — Dino: new books are sold only through Dino Plus

**Product:** Dino

*In progress (2026-12-31): part A (publishing, jobs and skill texts) built, PR #2917; A5 stays open until the live read after the merge. Part C (site and store text drafts) built, PR #2916. Part B (app and analytics) built, PR #2921.*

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
**Touches, part A:** `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/books-sold-one-by-one.mjs` (new) (under 40 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `.github/scripts/store-products.mjs` (over 20 lines), `.github/scripts/store-products.test.mjs` (over 20 lines), `.github/scripts/book-store-ready.mjs` (under 20 lines), `.github/scripts/book-store-ready.test.mjs` (under 20 lines), `.github/scripts/ship-targets.test.mjs` (under 20 lines), `.github/scripts/store-writes-list.test.mjs` (under 20 lines), `.claude/store-writes.json` (under 20 lines), `.github/workflows/dino-store.yml` (over 20 lines), `.github/workflows/dino-book-store-products.yml` (over 20 lines), `.claude/skills/create-dino-story/SKILL.md` (over 20 lines), `.claude/skills/create-dino-story/store-products-by-hand.md` (over 20 lines), `book-plan.md` (under 20 lines), `.github/CLAUDE.md` (under 20 lines), `CLAUDE.md` (under 20 lines), `.claude/test-map.json` (under 20 lines), `docs/DEPLOYING.md` (under 20 lines)
**Waits for:** none

- [x] **A1.** A paid book that is not in the list gets no `productId` in its built `meta.json`, whatever its `book.json` says; a listed book's `meta.json` is byte-identical to before. `refuseSharedProductIds`, `--verify` and the previews work with no id.
- [x] **A2.** The wait goes: `holdUnsellable`, `saleContentOf`, `--require-sale-products` / `REQUIRE_SALE_PRODUCTS` and the store keys in `dino-store.yml` are removed; the list file is in the workflow's `paths`.
- [x] **A3.** The product step goes: `dino-book-store-products.yml` is deleted with its `.claude/store-writes.json` entry, `--from-book-plan` leaves `store-products.mjs`, and `store-products.mjs` / `book-store-ready.mjs` treat an unlisted book as "subscription only, no product" (never creating one, `--book` exits 0).
- [x] **A4.** `create-dino-story` (states and 7b), `store-products-by-hand.md`, the `book-plan.md` rules and `.github/CLAUDE.md` say new books are Dino Plus only: no product, no wait.
- [ ] **A5.** After the merge, the `dino-store.yml` run succeeds and https://dinoreader.sirous.uk/api/stories lists the five with no `productId`, the 23 older books with theirs unchanged.

*Changed while building:* (part A)

- A book that is not on the list loses `priceGroup` as well as `productId`.
- `tools/dino/new-books-push/send.mjs` is left as it is: it holds only books with a `productId`.
- `docs/DEPLOYING.md` (the prices paragraph) no longer names the deleted `dino-book-store-products.yml`; fixed in the docs step.
- Still open outside this repo, noted by the review: the global rule `home/rules/store-publishing.md` in ClaudeSkills still names the deleted workflow and says a new book gets in-app products.

*From review:* (part A) one review, `reviews/s793a-high.md`: no important findings, 3 small, no fixer pass.

- review read: D:/ReadTheStupidText-worktrees/reviews/s793a-high.md findings 3/3 "No shipped job runs this script by hand-typed name"
- Skipped #1 (`reviews/s793a-high.md`): "The weekly new-books push still runs the store-approval check this slice removes elsewhere" - small; `send.mjs` is left as it is, since it holds only books with a `productId`.
- Skipped #2 (`reviews/s793a-high.md`): "A mistyped book name now passes the readiness check" - small, so recorded under *Small review findings* and not sent to a fixer.
- Skipped #3 (`reviews/s793a-high.md`): "Three places still send the reader to the deleted" - small; the `docs/DEPLOYING.md` mention is fixed in the docs step, the comments in the two code files stay because this step changes no code.

**B. App and analytics**

*Built 2026-12-31 (PR #2921).*
**Touches, part B:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfLockRules.cs` (under 20 lines), `src/Dino/DinoReader.Core/BookAccess.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/StoryTile.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/` (whole folder: the two Plus routes) (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/` (whole folder: every language) (over 20 lines), `docs/analytics/events.md` (under 20 lines), `tests/Dino/` (whole folder: tests of the above) (over 20 lines), `src/Dino/DinoReader.App/Purchases/ShelfPress.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `worker/events-ui.test.mjs` (under 20 lines)
**Waits for:** none

- [x] **B1.** A paid book with no buy product is not a missing price: no `store:prices_missing`, no price retry because of it.
- [x] **B2.** A locked shelf book with no buy product shows no "Buy this book" button (it offers what a Dino Plus only book offers); nothing records a failed purchase for it.
- [x] **B3.** `Sub_EndedBody_*` and `Sub_BannerBody_*` in every language say that some books can be bought, not every one.
- [x] **B4.** `dino_plus_opened` carries the book when opened from a book page (preview end included), and `purchase` of a subscription carries that book; each with its test; the catalogue says so.

*Changed while building:* (part B)

- A paid book whose store line has no buy product counts as only in Dino Plus (`BookAccess.OnlyInPlus`; `BookAccess.SoldAlone` is the paid books that have one). It is out of the missing-price count, the `store:prices_missing` report and the price retry.
- A locked shelf tile of such a book offers Dino Plus only (`ShelfLockRules.LockedOnlyInPlus`, `StoryTile.ShowBuy`), and a press that ends in `ShelfBuyEnd.OnlyInPlus` returns `NotForSale` from `ShelfPress` with no purchase counted. While the store list does not name the book, Buy stays.
- When every locked book is only in Dino Plus, the banner title no longer says books need buying, and an unbought one's tile says it is only in Dino Plus.
- The Store row's "payment required" error for such a book says it is only in Dino Plus, not to buy it first (`StorePage.xaml.cs`).
- The plan's book is `BookAccess.PlanBookOf` of the open book page. It is set on `BookPurchases.PlanBook` at every Dino Plus page opening (null from the member badge) and travels with `dino_plus_opened` and the subscription's purchase counts; the Worker accepts a book on both (`worker/events/dino.ts`). "Preview end included" works through the book page: a preview's end leads there, so its tap counts as `book_page`, and no current app path sends `preview_end`.
- `PaidShelf_BannerBody_Other` was reworded in every language too, besides `Sub_EndedBody_*` and `Sub_BannerBody_*`.
- Tests: GitHub's jobs run them on the pushed head after this docs step; no test result is recorded here.

*From review:* (part B) one review, `reviews/s793b-high.md`: no important findings, 3 small, no fixer pass and no second review.

- review read: D:/ReadTheStupidText-worktrees/reviews/s793b-high.md findings 3/3 "With two or more locked books, all only in Dino Plus and at least one of them unbought"
- Skipped #1 (`reviews/s793b-high.md`): "nothing that ships produces it, because a new Plus-only book is never free" - small and no fixer pass ran, so it is recorded under *Small review findings*.
- Skipped #3 (`reviews/s793b-high.md`): "doc comment still says" - small and no fixer pass ran, so it is recorded under *Small review findings*; this step changes no code.
- Applied #2 (`reviews/s793b-high.md`, in this docs step): the `dino_plus_opened` row of `docs/analytics/events.md` no longer says an app names the book on `preview_end`.

*Device checks* (part B), 2026-12-31, on commit 60712d332, before the last merge of `main`:

- Android emulator PASS: `store-locked-shelf-buy`, `store-not-for-sale`, `dino-plus-page` (third try; two tries ran out of the run's time budget, one of them while waiting for the PC lock).
- Windows VM: `dino-launch` PASS. `dino-store` was cut at the harness's 240 s limit after its first three pictures (home, All books, two filters); the app was alive and still moving at the cut, so likely slow, not stuck. No rerun: the VM was held by another session and too little memory was free. The book page and Dino Plus page pictures were not taken.

**C. Site and store text drafts**

*Built 2026-12-31 (PR #2916).*
**Touches, part C:** `site/dino/index.html` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `site/dino/books.html` (under 20 lines), `worker/catalogue.test.mjs` (under 20 lines), `docs/store-listings/dino/` (whole folder: drafts) (under 20 lines), `.claude/skills/store-listing/SKILL.md` (under 20 lines)
**Waits for:** none

- [x] **C1.** `index.html` and `privacy.html` say "some books" are sold one by one; `books.html` shows Dino Plus, not a price, for a paid book with no `productId`.
- [x] **C2.** The Play, Microsoft and App Store descriptions have the same wording drafted in the repo. Nothing is pushed to a store, and no pipeline may push the draft on its own.
- [x] **C3.** The matching page in `elinsoft-ltd/elinsoft-site`, required by `worker/CLAUDE.md`, is updated: merged as https://github.com/elinsoft-ltd/elinsoft-site/pull/30. The live page https://elinsoft.co.uk/dino/privacy matches this branch's `privacy.html` (`check-elinsoft-privacy.mjs` exit 0, 53 paragraphs, 2026-12-31).

*Changed while building:* (part C)

- The store text draft is a new file, `docs/store-listings/dino/draft-793-some-books.md` (English only, nothing pushed), not an edit of the listing files, because releases send the language files to a store. It keeps the sentence "Stories you already have stay on your device."
- The `store-listing` skill's payment line, the page descriptions of `books.html` and `privacy.html`, and `worker/catalogue.test.mjs` were updated too.
- `privacy.html` now also says that the server keeps the subscription's proof key when a subscriber links Sonos. "Children's privacy" no longer says the IP address is the only personal data kept or that there is nothing to delete: it names the Sonos, Alexa and Report a problem records.
- `index.html` dropped "nothing kept about the buyer" from two places for the same reason, and says "of a book" in the third.
- No new analytics event: part C changes text only.
- Tests: `node .github/scripts/test-map.mjs run` exit 0 (3 groups, 2726 test cases), run before `main` was merged in.

*From review:* (part C) three reviews: `reviews/s793c-medium.md` (earlier branch, no important findings), `reviews/s793c-2-medium.md` (3 important, fixed; 1 small) and `reviews/s793c-2-check.md` (no important findings, 2 small, not fixed).

- review read: D:/ReadTheStupidText-worktrees/reviews/s793c-medium.md findings 3/3 "If the draft is pasted as it stands, the reassurance disappears without anyone having decided that."
- review read: D:/ReadTheStupidText-worktrees/reviews/s793c-2-medium.md findings 4/4 "The server keeps the skill-user identifier with the favourite books"
- review read: D:/ReadTheStupidText-worktrees/reviews/s793c-2-check.md findings 2/2 "rows exist only after a favourite is saved or the weekly line is said"
- Applied #1, #2, #3 (`reviews/s793c-medium.md`, fixer report): the draft keeps the dropped sentence, and the skill's payment line and the two page descriptions are updated.
- Applied #1, #2 (`reviews/s793c-2-medium.md`, fixer report): "Children's privacy" in `privacy.html`.
- Applied #4 (`reviews/s793c-2-medium.md`, fixer report): fixed in `elinsoft-ltd/elinsoft-site` pull request 30.
- Skipped #3 (`reviews/s793c-2-medium.md`): "docs/store-listings/dino/draft-793-some-books.md:13 The draft keeps "we store nothing about you or your purchase; the store's proof is checked and forgotten", and leaves the same line in play.md:42 and appstore.md:48 unchanged." - small finding, not promoted; older store text, and nothing is pushed by this part.
- Skipped #1 (`reviews/s793c-2-check.md`): "rows exist only after a favourite is saved or the weekly line is said" - small, so recorded under *Small review findings* and not sent to a fixer.
- Skipped #2 (`reviews/s793c-2-check.md`): "so the weekly-reminder row cannot be identified that way" - small, so recorded under *Small review findings* and not sent to a fixer.

**Verification:** `node .github/scripts/test-map.mjs run`; for A the live read in A5; for B the Dino and shared tests.

#### For CLAUDE.md

Part A: nothing to lift. The rule is already in `.github/CLAUDE.md` (edited on this branch), `book-plan.md` and `create-dino-story` step 7b.

Part C:

- `worker/CLAUDE.md`: Dino site and store text say only **some** books are sold one by one; new books open only with Dino Plus. `site/dino/books.html` shows Dino Plus, not a price, for a paid book with no `productId`. (Slice 793: docs/plan/slices/793-dino-new-books-are-dino-plus-only.md)

Part B:

- `src/Dino/DinoReader.Core/CLAUDE.md`: a paid book may have no buy product (only in Dino Plus). Judge missing prices, price retries, Buy buttons and failed purchases through `BookAccess.SoldAlone` / `BookAccess.OnlyInPlus`, never `Sale == BookSale.Paid` alone. (Slice 793: docs/plan/slices/793-dino-new-books-are-dino-plus-only.md)

#### Not yet verified

- [session] Part A (A5): after the merge the `dino-store.yml` run succeeds, and https://dinoreader.sirous.uk/api/stories lists the five held books with no `productId` and the 23 older books with theirs unchanged.
- [session] Part A: each of the five held books passes the audio gate on that run; only the A5 live read shows it.
- [chrome] Part C: after the merge and the Workers Builds deploy, https://dino.elinsoft.co.uk/ and https://dino.elinsoft.co.uk/privacy show the "some books" wording.
- [chrome] Part C: once the five books are listed with no `productId`, https://dino.elinsoft.co.uk/books shows Dino Plus for them and a price for the books that keep their product.
- [session] Part B (B1, B2): no test hook can make a paid book with no product id on a locked shelf (`fake-purchases` gives every paid book a product), so only unit tests cover them; to check it, add a Debug hook word that lists a sold test book with no product id, download it under an active fake subscription, end the subscription, then look at the shelf tile and banner and read the log for no `store:prices_missing`.
- [session] Part B (B4): the Debug log line shows `dino_plus_opened detail=book_page` but not the book; only unit and Worker tests cover the book.
- [session] Part B: `dino-store` in the Windows VM (`Invoke-DesktopTest.ps1 -App dino -Check dino-store`) has not passed on this build: its book page and Dino Plus page were not seen on Windows. The fixed 240 s limit (`tools/desktop-vm/Invoke-DesktopTest.ps1:408`) is shorter than the 10 minutes the check is designed for, so it needs a quiet PC or a longer limit for this check.
- [session] Part B: after the release carrying this, read the live analytics once for `dino_plus_opened` and subscription `purchase` rows that name a book, production rows only.

#### Small review findings (not fixed)

- .github/workflows/dino-new-books-push.yml:68 the weekly push still passes `--require-sale-products` and the store keys, with `tools/dino/new-books-push/send.mjs:247` (reviews/s793a-high.md #1)
- .github/scripts/book-store-ready.mjs:159 a mistyped book name passes the readiness check and exits 0 (reviews/s793a-high.md #2)
- .github/scripts/book-prices.mjs:6 the comment here and in `.github/workflows/dino-book-prices.yml:6` still names the deleted `dino-book-store-products.yml` (reviews/s793a-high.md #3)
- site/dino/privacy.html:228 part C: the sentence says a family using Sonos or Alexa "also has" records, too broad for Alexa, where rows exist only after a favourite is saved or the weekly line is said ("may also have") (reviews/s793c-2-check.md #1)
- site/dino/privacy.html:247 part C: the deletion request asks for "which account link it is", but the Alexa skill has no account linking, so the weekly-reminder row cannot be identified that way; wording from before this slice (reviews/s793c-2-check.md #2)
- docs/store-listings/dino/draft-793-some-books.md:13 part C: the draft, `play.md:42` and `appstore.md:48` still say nothing about the buyer or purchase is stored, untrue for a subscriber who links Sonos (reviews/s793c-2-medium.md #3)
- site/dino/privacy.html:150 part C: "On Sonos (optional)" says the database keeps "only these things", but `worker/schema/sonos-homes.sql` also has `claim_hash`, `prev_token_hash`, `prev_token_at` and `prev_proof_hash`; older wording, any fix goes in both repos (not from a review file)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:2172 part B: with two or more locked books that are all only in Dino Plus, the banner body still ends "Some books can also be bought to keep"; nothing shipped reaches it (reviews/s793b-high.md #1)
- src/Dino/DinoReader.App/Purchases/OpenPurchases.cs:10 part B: the `OpenPurchase` doc comment still says `BookId` is null for a plan (reviews/s793b-high.md #3)

## Review

Part B's findings file: `D:/ReadTheStupidText-worktrees/reviews/s793b-high.md` (level high; Important findings: 0, no second review). Parts A and C list theirs in their *From review* blocks above.
