# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

All 396 lines open on 2026-12-26 were triaged by Slice 750 (`docs/plan/slices/750-dino-feedback-loop-2026-12-24-leftovers.md`, item A5): 8 were already fixed and deleted, 388 are in its parts B to U. Lines held by Slice 704 part A, 719 or 746 stay in those slices' files. The lines open on 2026-12-30 are in Slice 780. A new section goes below, newest first.

### Slice 779: Dino: the `store-tablet` and `spkfirst-pages` flows fail

- .maestro/dino/spkfirst-pages.yaml:55 the StoryTile wait after the import cannot show the tortoise landed (reviews/s779-medium-2.md #1)
- .maestro/dino/spkfirst-pages.yaml:5 the expect-log line is tied to the typed id (reviews/s779-medium-2.md #2)

### Slice 773: Dino: people who already have the free books keep them, and new users get two others

- `.maestro/dino/high-res-limited-then-wifi.yaml:6` the header says `high-res-swap-on-wifi` needs the downloaded book's high-res pack; any due book satisfies it (`reviews/s773c-medium-4.md` #1).
- `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs:804` once A6 is built, the two `open-book` calls of the three high-res flows may push two reading screens (read from the code, not run) (`reviews/s773c-medium-4.md` #2).
- src/Dino/DinoReader.App/StoreClient.cs:1312 `kept_free` `refused` also counts a final 429 or 503, once per request, so one outage over-counts (reviews/s773a-medium-2.md #1; PR #2818 comment 8211603502 #4)
- tests/Dino/DinoReader.Tests/KeptFreeBooksTests.cs:47 the wiring tests copy the app's conditions instead of calling app code (PR #2818 comment 8211603502 #5)
- src/Dino/DinoReader.App/Purchases/BookSales.Kept.cs:19 a kept book downloaded or updated before the settings load is not counted (reviews/s773a-medium.md #1)
- src/Dino/DinoReader.App/StoreClient.cs:259 before the shelf has been read, an unrecorded kept copy is taken as not kept; the next try works (reviews/s773a-medium-2.md #2)
- src/Dino/DinoReader.App/StoreClient.cs:1038 `_keptHold` has one slot per book id, so one finishing run drops another run's hold on the same book (reviews/s773a-medium-2.md #3)
- src/Dino/DinoReader.Core/SubscriptionAccess.cs:355 a shelf stamp between a download's import and `RecordUnlock` could write `Free` for a subscriber's copy; not reproduced (reviews/s773a-medium-2.md #4)
- src/Dino/DinoReader.Core/StoreFileProof.cs:22 the `IsKeptRequest` comment still says "no proof" (reviews/s773a-medium-2.md #5)
- src/Dino/DinoReader.App/StoreClient.cs:1461 `Fetchable` and `BookUpdater`'s `MayUpdate` can give two "on shelf" answers for one book; no shipped caller shows it (reviews/s773a-medium-2.md #6)
- src/Dino/DinoReader.App/Purchases/BookSales.Kept.cs:66 a backup made before the first store read misses an unrecorded kept copy (reviews/s773a-medium-2.md #7)
- src/Dino/DinoReader.App/Purchases/BookSales.Kept.cs:15 the comments of `IsKeptForRequest` and `IsKeptAndSold` no longer describe the request-time answer; only the comments are stale (as part A recorded it)
- tools/phone/checks/kept-free-books.ps1:193 the `[StoreOrder]` line cannot show whether a kept book would lose its Buy button (reviews/s773a-medium-3.md #1)
- tools/phone/checks/kept-free-books.ps1:194 the "no record" assertion also passes when the records cannot be read (reviews/s773a-medium-3.md #2)
- tools/phone/checks/kept-free-books.ps1:73 `banners locked=1` does not say which book is locked; only the third process ties it to the control (reviews/s773a-medium-3.md #3)
- tools/phone/checks/kept-free-books.ps1:173 the record checks after removal and re-download cannot fail, since the hook skips the app's record clean-up (reviews/s773a-medium-3.md #4)
- tools/phone/checks/kept-free-books.ps1:196 the check ends with the dev app running and its state changed (reviews/s773a-medium-3.md #5)
- tools/phone/checks/kept-free-books.ps1:159 the added sound listing assumes the phone's sound language is English (reviews/s773a-medium-3.md #6)
- worker/events/dino.ts:221 the comment says the book is one of the 4, but the rule accepts `kept_free` about any store book (reviews/s773b-medium.md #2)
- worker/stories.test.mjs:235 no test of the listening route with the header, nor of a refused proof on audio (reviews/s773b-medium.md #3)
- worker/kept-free.ts:18 the header can be made up by anyone, which opens those 4 books only; the recorded design, Decision 181 (reviews/s773b-medium.md #4)
- worker/stories.ts:1281 a kept request that also carries a proof gets 503 or 429 when the store cannot be asked or the limit is reached; as B1 says (reviews/s773b-high.md #1)
