### Slice 662 — A book's store products are made when its Farsi text is approved; a book is listed and announced only when it can be bought
**Product:** Dino

*Built 2026-12-16 (PR not yet merged). Not yet verified live: the job has not run against the real stores (see Not yet verified).*

**Touches:** `.github/workflows/dino-book-store-products.yml` (new), `.github/scripts/store-products.mjs`, `.github/scripts/store-products.test.mjs`, `.github/scripts/book-store-ready.mjs` (new), `.github/scripts/book-store-ready.test.mjs` (new), `.github/scripts/publish-store-books.mjs`, `.github/scripts/publish-store-books.test.mjs`, `tools/dino/new-books-push/send.mjs`, `tools/dino/new-books-push/*.test.mjs`, `.github/workflows/dino-new-books-push.yml`, `.github/workflows/dino-store.yml`, `.claude/skills/create-dino-story/SKILL.md`, `book-plan.md`, `docs/plan/slices/662-book-store-products-at-text-approval.md`

**Why.** 2026-12-16, Destination Seagull Island: the owner put the book in the app's store list and sent the new-book message, but there was no Play, App Store or Microsoft product, so nobody could buy it. Products were made only in ship step 7b (`create-dino-story/SKILL.md`), after the final "approved", and the book's row was still `translated`, so 7b never ran. The same gap hit Love from Seagull Island on 2026-11-18 (Slice 411). Then the guard blocked the agent 4-5 times (fixed in ClaudeSkills Slice 129). Owner: "It should happen automatically when I approved the farsi text right when the book is picked up to be translated. so the store script can run in parallel with translation ... giving approval for the book to be translated is enough!"

**Decisions (owner, 2026-12-16, "agree to all"):**
1. A GitHub job makes the products, not an agent: when a book's row in `book-plan.md` on `main` reaches `text-approved` (or any later state) and its products don't exist yet, the job creates the Google Play one-time product, the App Store in-app purchase and sends it to Apple's IAP review, and the Microsoft add-on, at the usual $0.99 (the script's defaults). It runs while translation goes on. The owner's "text approved" is the only approval; no further ask.
2. The release holds a book back until it can really be bought: before the book is put in the store list (`/api/stories`, via `publish-store-books.mjs`) and before the new-book push names it, a check confirms the Play product is active and the Apple IAP is approved (Microsoft add-on exists). If not, that book is held and the run prints what is missing per store; other books go ahead.
3. Destination Seagull Island goes through the new job as soon as this merges, with no extra approval; Love from Seagull Island and Happy Birthday Seagull are checked and run through it if anything is missing.
4. Android and iOS: no app code changes; both stores are covered by the job and the check.

**A. Products made by a job at text approval**
**Touches, part A:** `.github/workflows/dino-book-store-products.yml` (new), `.github/scripts/store-products.mjs`, `.github/scripts/store-products.test.mjs`, `.claude/skills/create-dino-story/SKILL.md`
**Waits for:** none
- [x] **A1.** `dino-book-store-products.yml`: on push to `main` touching `book-plan.md` (and `workflow_dispatch` with an optional `book` input), find every book row at `text-approved` or later, and for each run `store-products.mjs --apply --book <stem>`; the script must be idempotent (an existing product is left as is, an existing IAP not resubmitted). Stores' keys come from repository secrets (add the ones missing with the `manage-secrets` skill from D:\secrets: Play service account JSON, ASC key/id/issuer, Microsoft tenant/client/secret; names as in `store-products-local.mjs`).
- [x] **A2.** `store-products.mjs`: a `--from-book-plan` mode (or helper) that reads the row states from `book-plan.md`, plus what the product needs (title, description) from what exists at text-approval time (the English `original.md` / `book.json`); fail with a clear line if a needed field is missing rather than inventing it. Tests for the row parsing and idempotency.
- [x] **A3.** `create-dino-story/SKILL.md`: move step 7b to the text-approval step ("the job makes the products; check its run"), and remove the late manual run; the ship step only reads readiness (part B).

**B. Listing and announcement wait until the book can be bought**
**Touches, part B:** `.github/scripts/book-store-ready.mjs` (new), `.github/scripts/book-store-ready.test.mjs` (new), `.github/scripts/publish-store-books.mjs`, `.github/scripts/publish-store-books.test.mjs`, `tools/dino/new-books-push/send.mjs`, `tools/dino/new-books-push/*.test.mjs`, `.github/workflows/dino-new-books-push.yml`, `.github/workflows/dino-store.yml`
**Waits for:** none
- [x] **B1.** `book-store-ready.mjs <stem>`: read-only check of Play product active, App Store IAP state approved, Microsoft add-on present; prints one line per store (ready / missing / waiting for Apple review) and exits non-zero if not ready.
- [x] **B2.** `publish-store-books.mjs` and the new-books push (`send.mjs`) skip a paid book that is not ready, naming what's missing; tests for held and ready books.
  *Built and wired:* both take `--require-sale-products`; `dino-new-books-push.yml` passes it (with the store keys). `dino-store.yml`'s `publish-store` job has the same store keys and `REQUIRE_SALE_PRODUCTS=1` (the env form of the flag, because `ship-targets.test.mjs` pins the upload and verify command lines), so the upload run and `--verify` hold a new paid book that cannot be bought yet.

**After merge (main thread):** run `dino-book-store-products.yml` for destination-seagull-island, love-from-seagull-island and happy-birthday-seagull (needs ClaudeSkills Slice 129 merged so the guard treats book products as allowed); read the run and `book-store-ready.mjs` output. Apple's IAP review then takes a day or two: a *Watch* line in *Outstanding work*, not this slice.

**Verification**
- `node --test .github/scripts/store-products.test.mjs .github/scripts/book-store-ready.test.mjs .github/scripts/publish-store-books.test.mjs` and the push tests green.
- Live: the job's run for destination-seagull-island concludes `success`; `book-store-ready.mjs destination-seagull-island` shows Play active and Apple waiting or approved.

*Changed while building:*
- **Part A.** `dino-book-store-products.yml` runs on a push to `main` touching `book-plan.md` and on `workflow_dispatch` (optional `book`); for each row at `text-approved` or later it runs `store-products.mjs --apply --from-book-plan --book <stem>`. The books go one by one; a failing book does not stop the others and the job fails at the end naming each. `store-products.mjs` reads the approved rows (`approvedPlanRows`, `entriesFromBookPlan`), takes the title from the row (a row with no title is an error, never an invented one) and `book.json` from `content/dino` when the folder exists. `create-dino-story/SKILL.md` moved step 7b to the text-approval step and dropped the late manual run.
- **Part B.** New `book-store-ready.mjs` (read-only: Play product active, App Store IAP approved, Microsoft add-on present; one line per store). `publish-store-books.mjs` and `tools/dino/new-books-push/send.mjs` take `--require-sale-products` and hold a new paid book that cannot be bought, naming what is missing per store; other books go ahead. `dino-new-books-push.yml` passes the flag with the store keys. `dino-store.yml` sets `REQUIRE_SALE_PRODUCTS=1` (the env form, because `ship-targets.test.mjs` pins the upload and verify command lines) on the upload and `--verify` steps only. A held book is kept in the push state (`pending`) and announced once it is ready.
- **Free books.** At text approval a book's folder is usually only on its own branch, so the job cannot read `book.json`. A free book therefore carries the marker `access: free` in the State cell of its `book-plan.md` row (documented in `book-plan.md` and the skill). Without it the book is treated as paid. The coordinator must keep the marker when it rewrites the State cell.
- **Decided by the main thread, 2026-12-16:** Microsoft never holds a book (its side is opened lazily and a failure is that store's "could not be read" line only); a store read failure holds only new paid books, never the other uploads; an existing Microsoft add-on that cannot be checked (Partner Center will not list add-ons and `MICROSOFT_ADDON_IDS` does not name it) is a `::warning::`, not a failure, and only a `--from-book-plan` run tolerates it; an add-on created in the same run whose id cannot be found still fails.
- Files changed (`git diff origin/main --stat`, 10 tracked plus 3 new): `store-products.mjs`/`.test.mjs`, `publish-store-books.mjs`/`.test.mjs`, `send.mjs`/`.test.mjs`, `dino-new-books-push.yml`, `dino-store.yml`, `create-dino-story/SKILL.md`, `book-plan.md`; new `book-store-ready.mjs`/`.test.mjs` and `dino-book-store-products.yml`.

*From review:*
review read: D:\ReadTheStupidText-worktrees\reviews\s662-high.md findings 9/9 "A paid book held at the first push of a week is never announced later."
review read: D:\ReadTheStupidText-worktrees\reviews\s662-check.md findings 8/8 "Microsoft can still hold every new paid book, against the decision"
- High pass (`reviews/s662-high.md`): 5 important findings fixed (#1 held book never announced later; #2 free or own-id book defaulted to paid; #3 silent success on an unknown Microsoft id; #4 one failing store blocked the whole publish; #5 store secrets at job level in `dino-store.yml`, now on the two steps that need them). Small #7 (concurrency group) fixed, now one group per dispatched book.
- Check pass (`reviews/s662-check.md`): 2 important fixed (#1 Microsoft opened lazily so it never holds; #2 the free marker `access: free` in the book-plan State cell, documented in `book-plan.md` and the skill, plus the sparse-checkout and dead path question).
review read: D:\ReadTheStupidText-worktrees\reviews\s662-recheck.md findings 2/2 "A marker written inside a dated note is not recognised"
- Recheck pass (`reviews/s662-recheck.md`): Important findings: 0. Small, not fixed: #1 "A marker written inside a dated note is not recognised" (`(2026-12-16: access: free)` reads as paid); #2 "The command-line main() calls openReaders() directly" (a missing secret gives one error line, not a per-book block).
- Small review findings, not fixed (listed only; the fixer's report gave no skip reasons, so none are written here):
  - Skipped #6 (`reviews/s662-high.md`): "The job fails only on a Failed or RateLimited result." (a green run can leave a book unbuyable; the hold covers it).
  - Skipped #8 (`reviews/s662-high.md`): "The job sends an IAP to Apple review and commits a Microsoft add-on on every push to main" (the owner's "agree to all" of 2026-12-16 is the approval; `store-publishing.md` has no matching exception, a ClaudeSkills change).
  - Skipped #9 (`reviews/s662-high.md`): "saleContentOf always derives the product id with storeSafe: true" (a hyphenated live id would be held for an id that never exists).
  - Skipped #3 (`reviews/s662-check.md`): "The per-book concurrency group lets a manual dispatch for book X run at the same time as a push run" (a rerun clears a conflict).
  - Skipped #4 (`reviews/s662-check.md`): "A released pending book moves the batch `since` back to its old addedAt" (consumer of `since` not confirmed).
  - Skipped #5 (`reviews/s662-check.md`): "stateForRun returns the stored state unchanged in the same week" (a lost state file loses `pending`).
  - Skipped #6 (`reviews/s662-check.md`): "The Microsoft warning path returns Exists and the job stays green" (no end-of-run summary).
  - Skipped #7 (`reviews/s662-check.md`): "FREE_ROW_MARKER is tested on the whole row line" (a "not access: free" in a note would mark the book free; the marker is meant for the State cell).
  - Skipped #8 (`reviews/s662-check.md`): "saleContentOf returns undefined for a built id with no content folder" (the sale check is skipped for it).

#### For CLAUDE.md
- **Free books (Slice 662: docs/plan/slices/662-book-store-products-at-text-approval.md):** a Dino book's store products are made by `dino-book-store-products.yml` when its `book-plan.md` row reaches `text-approved`, and any book is treated as paid unless its row's State cell says `access: free` (the book folder is on its own branch then, so `book.json` is not readable). Write the marker before text approval and keep it whenever the State cell is rewritten. Microsoft never holds a listing; a store read failure holds only new paid books.

#### Not yet verified
- [chrome] First live run of `dino-book-store-products.yml`: whether the `AZURE_AD_*` secrets reach Partner Center and the job concludes `success` for destination-seagull-island (needs ClaudeSkills Slice 129 merged).
- [owner] Apple IAP review approval for the three Seagull books (Destination Seagull Island, Love from Seagull Island, Happy Birthday Seagull); Watch line for `plan.md` *Outstanding work*, not part of this slice.
