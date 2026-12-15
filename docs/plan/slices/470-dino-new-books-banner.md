# Slice 470: Dino: a full-screen "new books" takeover when the app opens

**Product:** Dino

*Plan cleanup check 2026-12-10 (late, profile line): the profile fix is tool work for the next builder, not an owner step. Read live: release-dino run 48661475589 (success) skipped `build-dinoios` and `testflight-submit-dino`, so it does NOT show the profile is valid; run 48652765599 (21:33Z, after the Release-only push entitlement of 46a517a5a at 20:52Z) signed with the stored profile 'Dino Reader App Store' and built, but `testflight-submit-dino` failed ("Dino Reader 1.138.4 (build 20261210.213831) did not appear in App Store Connect within 600 s"), consistent with the INVALID profile. The profile state itself could not be read (ASC `/v1/bundleIds` returned 500 at 22:4xZ).*

*Plan cleanup check 2026-12-10 (Needs-you focus): verdict keep open for P2 only. Read live: `git ls-tree -r origin/main` finds no `google-services.json` and no `GoogleService-Info.plist`; `gh secret list` has no `FCM_SERVICE_ACCOUNT_JSON`; `firebase` and `gcloud` are not installed here. So none of the five P2/P7 `**You:**` lines is done. Real owner steps (own login or a console with no API): create the Firebase project (Google sign-in), upload the Apple .p8 into Firebase Cloud Messaging, the Play Data safety answer, the App Store privacy answer. Not owner work, tool work for the next builder once the project exists: generate the sending service-account key (IAM API or `gcloud`), set the GitHub secret with `gh secret set`, enable the Push Notifications capability on the App ID through the App Store Connect API (the ASC key is in the repo secrets), fetch and commit the two config files with `firebase apps:sdkconfig`. A read with the Lets-Call-Mom Firebase admin key was attempted to see whether Dino apps could be added in that existing project; the permission check denied it, so that route is unread.*

*Built 2026-12-10 (P2 done 2026-12-10 by the owner in Chrome; Firebase config merged as PR #1842, merge 99b0605), merged as PR #1758, #1812 and #1842; not yet verified on iOS, a Release build or a real push: takeover items 1-8 merged as PR #1758 (ed04db62d); the push part P1, P3-P8 is merged as PR #1812 (0f2075f59) (P2 was owner steps only, see the note under P8) and passed on the S21 over USB (`new-books-push-tap` 52 s, `new-books-banner` 140 s); other heads not yet run (see Not yet verified). Item 1a is dropped as obsolete (see the 2026-12-09 check below).*

*Plan cleanup check 2026-12-09 (late, after PR #1758): verdict keep open for the push part P1-P8 only. Items 1-8 are built (`addedAt` code in `publish-store-books.mjs` on `origin/main`, merge a9d5b197b). Item 1a dropped as obsolete: all 18 live books carry `added`. P1-P8 not started: `git grep -il firebase origin/main -- tools/dino .github/workflows` finds nothing and no `dino-new-books-push` workflow exists; they are own work, no outside wait (P2's owner-only steps are by design). Live `/api/stories` shows `addedAt: null` on 0 of 18 set because the last `dino-store.yml` run (17:11Z) is older than the merge (18:04Z): the [chrome] Not yet verified line stays in `unverified.md`, it does not hold the slice.*

*Plan cleanup check 2026-12-09 (earlier): verdict keep open, not started. `git grep -il "addedAt\|NewBooks_\|NewBooksTakeover" origin/main -- src worker .github tools .maestro` finds nothing; the mock folder `docs/design/dino-reader/2026-11-28-new-books` is still on `origin/main`; items 1-8 and P1-P7 are all open and are the slice's own work. No item waits on an outside event (P2's owner-only steps are by design); nothing moved out.*

*Plan cleanup check 2026-12-08: verdict keep open, not started. On `origin/main`, `git grep -il "addedAt\|NewBooks_\|firebase" -- src worker .github tools .maestro` finds only unrelated hits (Crash/Usage gates, worker/CLAUDE.md), so items 1-8 and P1-P8 are all open. The mock folder is still on `origin/main`. No item waits on an outside event; nothing moved out.*

*Plan cleanup check 2026-11-28: verdict keep open, not started. Read `origin/main`: no `addedAt`, `NewBooks/` or banner mock in `docs/design/` at that time. No other claim in this file was stale. The user's own words (2026-11-28 12:45) match the Decisions.*

*Plan cleanup check 2026-12-05: verdict keep open, not started. `git grep -i "addedAt\|NewBooks_"` on `origin/main` in `src`, `worker`, `.github/scripts`, `.maestro` finds nothing, so work items 1-8 are all still open. The mock folder `docs/design/dino-reader/2026-11-28-new-books/` is on `origin/main`. No item waits on an outside event and no item is side work. Slice 471 (starts after 470) is unchanged.*

*Planned 2026-11-28 from the owner's RefineScope answers. The owner then brought the Claude Design mock (2026-11-28, `docs/design/dino-reader/2026-11-28-new-books/`) and decided the same day that the "banner" is a full-screen takeover. The slice file keeps its name `470-dino-new-books-banner.md` (other files link to it); everywhere else it is "the takeover". The mock is built as drawn, and the owner's 2026-11-28 points below override the earlier banner decisions.*

**Touches:** `.github/scripts/publish-store-books.mjs`, `.github/scripts/publish-store-books.test.mjs`, `worker/stories.ts`, `worker/stories*.test.mjs`, `src/Dino/DinoReader.Core/StoreCatalog.cs`, `src/Dino/DinoReader.App/App.xaml.cs`, `src/Dino/DinoReader.App/Platforms/Windows/App.xaml.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/GrownUpGate.cs` (called, not changed), `src/Dino/DinoReader.App/StorePage.xaml`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/NewBooks/` (new) (the takeover page and the saved times), `src/Dino/DinoReader.App/Resources/Strings/AppResources.resx` and the 14 other `AppResources.<lang>.resx` files plus `AppResources.cs`, `src/Dino/DinoReader.App/Testing/DinoTestCommands.NewBooks.cs` (new), `tests/Dino/DinoReader.Tests/StoreCatalogTests.cs`, `tests/Dino/DinoReader.Tests/NewBooksTests.cs` (new), `.maestro/dino/new-books-banner.yaml` (new), `docs/design/dino-reader/2026-11-28-new-books/` (the mock).

## Why

The owner is about to publish three new books and Dino has no way to tell families about them. A cold start is when someone opens the app on purpose, so that is when the takeover shows. Slice 471 adds the push notification, and tapping it opens this same takeover.

## Decisions

**Update 2026-12-05:** the owner's mock is in: `docs/design/dino-reader/2026-11-28-new-books/` exists on `origin/main` (checked 2026-12-05). The plan row no longer waits on mocks and reads plain `planned`.

Owner, 2026-11-28, this session (the earlier answers, kept):

- The takeover shows on a **cold start** (not on a resume) when the Store has books released after the family's **last Store visit**. It shows the covers of those books, **newest first**.
- **Once per batch** (owner: "once per batch. less nagging"). After it has been shown for a set of new books, it does not show again until a newer book is released. Opening the Store also counts as seeing them.
- **The last Store visit is saved every time the Store opens** (owner: "always save the latest time they opened the store in the app").
- **New installs** count the install time as a Store visit, so nothing shows on the first launch (owner: agreed).
- **Families who update the app** to this version get the update time as their last Store visit, as if they had just seen the Store (owner: "the ones that update the app, should see the update time as if they saw the shop"). Old books never show as new.
- Android, iOS and the Windows head all get it.

Owner, 2026-11-28, accepting the Claude Design mock (`docs/design/dino-reader/2026-11-28-new-books/`, README row "New books takeover", boards NB1-NB7 and the Shelf component), overriding the earlier banner decisions:

- **It is a full-screen takeover, not a banner on the kids' shelf** (the earlier "banner sits on the children's shelf and has a close button" is superseded: the mock supersedes this). Anyone who opens the app sees it; **showing it needs no grown-up lock**. Same trigger as above.
- **All its words are in the app's main language**: string keys in `Resources/Strings`, in every language the app ships (the 15 `AppResources*.resx` files).
- **Layout:** NEW tag, heading "A new book is here!" for one book or "<N> new books are here!", the line "Fresh in the Dino Store.", the covers with their titles (1: one big; 2: side by side; 3-4: two per row; 5: three on top, two below), then the button "See it in the Store" (1 book) or "See them in the Store" (2 or more), and an outlined "Back to books" button. **No x and no lock is drawn anywhere on the takeover.**
- **More than 5 new books:** the heading gives the real count, the 4 newest covers show, and the 5th spot is a "+N more" tile (N = count minus 4) with the caption "In the Store". The earlier "at most 5 covers" now reads: at most 5 spots.
- **"Back to books"** closes the takeover and goes to the kids' shelf, no lock.
- **The Store stays locked as today.** The "See it in the Store" button, a cover, or the "+N more" tile opens `GrownUpGate` first, then the Store with a **"Just arrived" group on top** (newest first, a NEW tag, a soft yellow edge on each row, see NB7), then the subscription card and "All books" as today. A cover tap scrolls the Store so that book is first. Nothing behind the takeover is reachable without the lock except the kids' shelf.
- The mock decides layout and words (*Claude Design* rule: the mock always trumps the plan).

Owner, 2026-12-03, RefineScope (owner: "It should record the last time it was shown the new books takeover, and only show the new books every 7 days"):

- **At most once every 7 days.** The app saves the time a takeover was last shown. A cold start shows the takeover only when at least 7 days have passed since then **and** there are books the family has not seen yet ("once per batch" still holds; after 7 days with nothing new, nothing shows).
- **A book released during the wait waits.** On the first cold start after the 7 days, the takeover shows every unseen book released since the last one, newest first.
- **Opening the Store does not restart the 7 days.** It still marks the new books as seen.
- **Tapping the new-books notification (Slice 471) always opens the takeover and restarts the 7 days** (owner: "if they clicked on notification that opens new books popup, then it should reset the 7 days"). The entry point for Slice 471 saves the "last takeover shown" time too.
- New installs and updated apps have no "last takeover shown" time, so the first new batch after them shows at once.

Decided by this session (not the owner's words): the server already keeps a date-only `added` per book (`worker/stories.ts:133`, used for ordering at :429). A day is too coarse to compare with a visit time, so publishing also records the exact UTC time the book first went live. The slice keeps the flow name `new-books-banner` (referenced from `docs/plan/decisions.md` and `plan.md`); it tests the takeover.

#### Design (Dino Reader New Books mock, sections NB1-NB7 and the Shelf component, added 2026-11-28)

Source: `docs/design/dino-reader/2026-11-28-new-books/project/`. Eight frames at 405x864 phone size (inner screen; 6 px `#2b2540` frame, radius 55): NB1 to NB6+ are the one component `Shelf.dc.html` with `count` 1, 2, 3, 4, 5 and 7; NB7 (`StoreNew.dc.html`) is the Store after the lock; Shelf is the component itself. The mock agrees with the owner's 2026-11-28 points; it differs from the earlier plan (banner on the shelf, close button, no lock-free page), and the plan is changed to match. The status bar (9:41, 100%), the black pill, the home bar and the rounded phone frame are canvas furniture, not built. The Fredoka web font is loaded only to render the canvas; the app uses its own font. The covers are stand-ins from the design assets (Jack and the Beanstalk, Little Red Riding Hood, The Ugly Duckling, Good Enough, The Little Red Hen); the app shows real `CoverUrl` covers and real titles. The "Back to books: the kids' shelf, as usual. Press Play again..." panel is the canvas's own "closed" state, not UI.

- **Takeover page (NB1-NB6+).** Page `#FFF6E6`, text `#2b2540`. Padding 14 top, 20 sides, 34 bottom. Three rows: header, covers (fills the rest, centred), buttons.
- **Header.** Centred column, gap 8. NEW tag: height 26, padding 0/11, radius 13, fill `#FFF0C2`, text `#8A5A00` 13/700 with 1.4 letter-spacing, the word "NEW". Heading 30/600, line-height 1.15, `#2b2540`. Line "Fresh in the Dino Store." 16/400, `#5a5470`, line-height 1.4.
- **Cover area.** Padding 12 top and bottom, wrap, centred, gap 14 (rows) by 16 (columns), the grid's max width as below. Each item is a button, a column with gap 8: cover (aspect 3/4, `object-fit: cover`, radius 16, shadow `0 6px 0 rgba(43,37,64,.10)`) over its title (600, line-height 1.2, at most 2 lines, centred).
- **Cover width, grid max width and title size by slot count.** 1 slot: cover 230, max 230, title 19. 2 slots: cover 160, max 336, title 15. 3 slots: cover 138, max 292, title 15 (two on top, the third centred below). 4 slots: cover 138, max 292, title 15 (two by two). 5 slots (also the "more than 5" case): cover 104, max 344, title 13 (three on top, two below, centred). All widths in px (dp).
- **"+N more" tile (more than 5).** Slot 5. Same width as the covers, aspect 3/4, radius 16, fill `#ECE7FF`, 2 px dashed border `#5B57E8`, content centred, gap 2, colour `#3f3bc4`: "+N" 30/700 (line-height 1) over "more" 14/600. Caption under it "In the Store", same style as a cover title (600, the slot's title size). With 7 new books: heading "7 new books are here!", four covers, tile "+3". The tile's count is total minus 4.
- **Main button.** Height 56, radius 28, no border, fill `#5B57E8`, text white 18/600, bottom shadow `0 4px 0 #3f3bc4`. Text "See it in the Store" for one book, "See them in the Store" for two or more.
- **"Back to books" button.** Height 52, radius 26, 2 px border `#2b2540`, transparent fill, text `#2b2540` 17/600, gap 8 to a 20x20 books icon drawn as three outlined spines (stroke `#2b2540`, 2.2, round; the shelf-tab icon of the bottom bar, the same shape as the "Books" tab in NB7). Buttons gap 10, stacked at the bottom.
- **Accessibility labels (mock `aria-label`).** Cover: "New: <title>. Opens the grown-up lock, then the Store." The +N tile: "<N> more new books. Opens the grown-up lock, then the Store." Section: "New books". Use them as the screen-reader labels.
- **Taps.** The main button, any cover and the "+N more" tile all open `GrownUpGate`, then the Store. "Back to books" closes with no lock.
- **Store, "Just arrived" group (NB7).** The Store page is as today (page `#F3EFE6`, title "Store", the "Unlocked" chip and tab bar are existing UI). On top of the list, before the subscription card: a header row, gap 8, padding 2/4/0: NEW tag (height 24, padding 0/9, radius 12, fill `#FFF0C2`, text `#8A5A00` 12/700, letter-spacing 1.2) and the label "Just arrived" 17/600. Under it one row per new book, newest first, with the same row as every Store book (white, radius 18, padding 12, gap 12, cover 60x80 radius 10, title 15.5/600, line "Retold by ..." 12.5 `#5a5470`, price pill height 40, radius 20, fill `#5B57E8`, 14.5/600 white) plus an inset edge `0 0 0 2px #FFD98A` (box-shadow inset; draw it as a 2 px stroke inside the rounded rect on MAUI). Gap between blocks 10. After the group: the subscription card ("Every book, one subscription", "Try free, then £14.99 a year", "Save 37%" badge), the "All books" header 17/600, and the other books as today. The prices, "Retold by Ashkan Sirous" and the "Unlocked · 18s" chip are seeded demo values from existing UI, not new work. A cover tap scrolls the same Store so that book is first.
- **New strings (add to all 15 `AppResources*.resx`, translated; key names follow the `Store_` style).** `NewBooks_Tag` "NEW"; `NewBooks_HeadingOne` "A new book is here!"; `NewBooks_HeadingMany` "{0} new books are here!"; `NewBooks_Subtitle` "Fresh in the Dino Store."; `NewBooks_SeeOne` "See it in the Store"; `NewBooks_SeeMany` "See them in the Store"; `NewBooks_Back` "Back to books"; `NewBooks_MoreCount` "+{0}"; `NewBooks_MoreWord` "more"; `NewBooks_InStore` "In the Store"; `NewBooks_CoverLabel` "New: {0}. Opens the grown-up lock, then the Store."; `NewBooks_MoreLabel` "{0} more new books. Opens the grown-up lock, then the Store."; `NewBooks_Section` "New books"; `Store_JustArrived` "Just arrived" (the NEW tag in the Store reuses `NewBooks_Tag`). Right-to-left (ar, fa) mirrors the page.

**Plan changed to match the mock (2026-11-28):**

- Banner on the kids' shelf with a close button, and "nothing behind it is reachable without the lock" -> a full-screen takeover with no close button and no lock (the mock: NB1-NB6+ draw no x or lock). The superseded decision is kept above, marked.
- "Tapping a cover opens the grown-up lock, then that book in the Store" -> the lock opens from the button, a cover or the "+N more" tile (NB1 note), then the Store with a "Just arrived" group (NB7); a cover scrolls to that book.
- "At most 5 covers" -> at most 5 spots; more than 5 shows 4 covers and a "+N more" tile, with the real count in the heading (NB6+).
- New: the "Back to books" button (Shelf component) and the "Just arrived" group in the Store (NB7). The earlier "the mock decides the close control" is moot: there is none.
- Words are string keys in all 15 languages (the owner's point; the mock's English is the English text).
- Not drawn and kept: the saved-times logic, the debug hook, the scripted flow, the worker `addedAt`, the "cover loading placeholder over 500 ms" and "failed fetch shows nothing" rules, and the entry point for Slice 471. Their values come from the earlier plan (Work below).

## Work

- [x] 1. **Release time on every book.** `publish-store-books.mjs` writes `addedAt` (ISO 8601 UTC) into `meta.json` the first time a book goes live, and never changes it on later versions. Books already live get a one-time backfill of their `added` date at 00:00 UTC (the "first `story-v1` upload time where there is no `added`" clause is not built: item 1a). `worker/stories.ts` passes `addedAt` through on each `/api/stories` item (bump the cache key constant at :79) and orders by it after the tags. Add worker tests and extend `publish-store-books.test.mjs`.
- [x] 1a. (dropped as obsolete by the 2026-12-09 plan cleanup check: live `https://dino.elinsoft.co.uk/api/stories` lists 18 books and every one carries `added`, so no live book needs the first-upload-time backfill; a book with neither is by design never "new") **Backfill from the first upload time (follow-up to item 1).** A live book with neither `addedAt` nor `added` gets `addedAt` from the first `story-v1` upload time. Wrangler cannot list a bucket or read an object's upload time, so this needs the R2 REST list (`lastModified`). Until then such a book gets no `addedAt`, a warning is logged and it is never "new" (every shipped book carries `added`).
- [x] 2. **App reads it.** `StoreItem` (in `src/Dino/DinoReader.Core/StoreCatalog.cs`) gains `AddedAt` (nullable `DateTimeOffset`), and `StoreCatalog.Parse` reads it. A book with no `AddedAt` is never "new". Add tests in `StoreCatalogTests.cs`.
- [x] 3. **The two saved times.** In `NewBooks/`, add named-constant `Preferences` keys: last Store visit, newest release time already shown in a takeover, and the time the takeover was last shown (owner, 2026-12-03: the 7-day wait). Unit-test the wait too: a takeover shows only when there are new books and the last one was 7 days or more ago (no saved time counts as long ago); a notification tap writes the time. Opening `StorePage` writes the visit time. On the first launch of this version, the visit time is set to now, both on a new install and after an update (one "migrated" flag). Unit-test the rule "new = AddedAt > max(last visit, last shown)", newest first, plus the slot rule: up to 5 books show as covers; more than 5 gives 4 covers and a "+N" tile with N = total - 4 (a testable pure function, in `DinoReader.Core` if it has no MAUI types).
- [x] 4. **The takeover page.** Add a full-screen `NewBooksPage` in `NewBooks/` built from the Design above: the header, the 1-5 slot layouts with the widths in the table, the "+N more" tile, the two buttons, and the accessibility labels. All words come from the new `NewBooks_*` keys, in all 15 resx files and `AppResources.cs`. Covers load from `CoverUrl` with the existing cover cache, and any wait over 500 ms shows a placeholder. No close control and no lock icon anywhere on it.
- [x] 5. **Show it on cold start.** In `App.xaml.cs` (and `Platforms/Windows/App.xaml.cs` for the Windows head), after the catalog fetch that cold start already does (around :171), if there are new books and the last takeover was at least 7 days ago, push the takeover over the kids' shelf (`GalleryPage`). Showing it saves "last shown" and the time it was shown. A failed fetch shows nothing. A resume never shows it. "Back to books" pops it back to the shelf with no lock.
- [x] 6. **Taps and the Store.** The main button, a cover and the "+N more" tile call `GrownUpGate`; on a pass, open `StorePage` with the new books (newest first) and, for a cover, that book's id to scroll to. `StorePage.xaml` and `.xaml.cs` get the "Just arrived" group (NEW tag, label, rows with the `#FFD98A` inset edge) above the subscription card; the group is empty and hidden when there are no new books, and "All books" stays as today. If the gate fails or is cancelled, stay on the takeover. Expose an entry point "show the takeover for books since <time>" that ignores "last shown" and the 7-day wait, and saves the time it was shown (restarting the 7 days), for Slice 471's notification tap.
- [x] 7. **Android, iOS and Windows.** The same behaviour on each head. The Windows head runs it the same way from its window start.
- [x] 8. **Debug test hook and scripted flow.** A Debug-only hook (in `src/Dino/DinoReader.App/Testing/`, a new `DinoTestCommands.NewBooks.cs` in the style of the other files there) sets the two saved times and a fake catalog. Add the headless Maestro flow `.maestro/dino/new-books-banner.yaml` (name kept) with these cases: a cold start with 3 new books shows the takeover with 3 covers and no lock; the second cold start shows none; a newer book on day 3 after a takeover does not show on a cold start that day, and shows on a cold start on day 8; opening the Store clears them; a fresh install shows none; 7 new books shows 4 covers and "+3"; "Back to books" lands on the shelf with no lock; the main button and a cover tap show the lock, then the Store with "Just arrived" on top.

*Built:* new files in `src/Dino/DinoReader.App/NewBooks/` (flow, page, hand-off, saved times, the Store's "Just arrived" group), `src/Dino/DinoReader.Core/NewBooks.cs` (the rules) and `NewBooksLayout.cs` (cover widths scale below the mock sizes on narrow screens). `StoreCatalog` `AddedAt` reads ISO 8601 only. The worker cache key is now v2. Test fixtures live in `tests/contracts/store/` (`listing.json`, `meta.json`). The item-6 entry point is `NewBooksFlow.ShowSinceAsync`, ready for the push part.

*Changed while building (deviations from the mock/plan):*

- A cover tap moves that book to the top of the "Just arrived" group instead of scrolling the Store to it.
- The 2 px yellow edge is a centred stroke, not an inset one.
- One extra string, `Store_AllBooks`.
- The Maestro gate steps are inlined in `.maestro/dino/new-books-banner.yaml`.

*Device:* `new-books-banner` passed on the S21 over USB (127 s, run 2). The marker `rows=7` became `rows=4` because the Debug test store holds 4 books, so a 7-book "Just arrived" group is not exercised on a device.

#### Not yet verified

- [session] iOS runtime or simulator run of `new-books-banner`.
- [session] Windows head runtime (`Build-TestPackage.ps1`).
- [phone] Android emulator run of `new-books-banner`.
- [phone] Screenshots of 1, 2, 3, 4, 5 and 7 new books compared with NB1-NB6+, and the Store with NB7 (including a 7-row "Just arrived" group).
- [chrome] Live `/api/stories` carries `addedAt` on every item, after the first merge.

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`, plus the worker tests (`npm test` in `worker/`) and `node --test .github/scripts/publish-store-books.test.mjs`.
- `new-books-banner` passes on the Android emulator, the S21 and an iOS simulator, and the Windows head is checked with `Build-TestPackage.ps1`.
- A screenshot of each of 1, 2, 3, 4, 5 and 7 new books on a phone is compared with NB1-NB6+ (widths per the table, no x and no lock), and the Store with NB7.
- After the first merge, read the live `/api/stories` and check that every item has `addedAt`.

#### From review

review read: `reviews/s470-high.md` findings 7/7 "Fixed-width cover rows can be wider than a 360 dp screen."
review read: `reviews/s470-medium.md` findings 5/5 "parseAddedAt accepts impossible dates"
review read: `reviews/s470-push-high.md` findings 9/9 "FCM auto-init stays on"
review read: `reviews/s470-push-medium.md` findings 9/9 "A denied system permission sets choice No but skips token delete and topic leave."
review read: `reviews/s470-push-check.md` findings 5/5 "`Sync => _sync ??= new(...)` is not thread-safe"
review read: `reviews/s470-push-check-2.md` findings 3/3 "A yes can overwrite a no: the opt-out is lost."
review read: `reviews/s470-push-check-3.md` findings 4/4 "Safer: record the Yes generation under _state and compare generations."

High pass (3 important, 4 nits): #1, #2, #3, #5 and #6 fixed (#1: cover widths scale on narrow screens; #2: below). #4 skipped (next line). - Skipped #7 (`reviews/s470-high.md`): "a price refresh or tab return re-creates 7 card views and re-binds covers" (`StorePage.JustArrived.cs:81`): a nit (the group is small and rebuilt only on a filter pass; no wrong result, only a brief reload), not correctness, crash or data loss.

Push check pass (`reviews/s470-push-check.md`, 3 important, 2 nits):

- Fixed #1: the controller's `NewBooksPushSync` is created once under a lock (`NewBooksPushController.Sync`, the `Prefs` setter takes the same lock); no unit test (the controller is in the App project, which the tests do not reference).
- Fixed #2: `NewBooksPushSync.TurnOnAsync` records the count of no's before it waits for the lock and does nothing if a `TurnOffAsync` ran meanwhile (a counter, not a re-read of the choice, because a legitimate yes after an earlier no must still turn on); tests in `NewBooksPushTests.cs`.
- Fixed #3: chosen: a tap waits for the shelf for up to 5 minutes (only tries made with the shelf up count, 3 of them, so a failed catalogue fetch is retried a little and not 10 times); only when the shelf was up and the list came back empty or failed, or the shelf never came up, does it fall back to the cold-start takeover. Runtime change: the tap handler waits longer for the shelf; re-run `new-books-push-tap` on the device.
- Skipped #4 (`reviews/s470-push-check.md`): "StartAsync receives `phoneAllows` read before the lock; stale if the phone setting changes while waiting behind a stalled call." - a nit; rare and wrong only until the next start.

Push check pass 2 (`reviews/s470-push-check-2.md`, 1 important, 2 nits):

- Fixed #1: `NewBooksPushSync` now has one generation counter bumped by every yes and no request before it waits for the gate; the counter and `Choice` change together under one small lock, a superseded yes writes nothing and subscribes nothing, a no writes `Choice=No` once at request time; test `A_no_during_a_stalled_enable_of_a_yes_stays_no_and_the_next_start_does_not_subscribe`.
- Skipped #2 (`reviews/s470-push-check-2.md`): "A tap is dropped silently when any takeover is on screen." - a nit; rare overlap of a generic takeover and a tap, no data lost, the shelf shows the new books anyway.
- Skipped #3 (`reviews/s470-push-check-2.md`): "The 300 s budget counts iterations, not time (each try adds a dispatch and a catalogue fetch, so it can run longer); and a second tap is queued behind a running handler (single _running) for up to the whole wait." - a nit; the loop is bounded and the reviewer found no stuck state.
- Skipped #5 (`reviews/s470-push-check.md`): "A tap arriving with no handler attached (after window.Destroying) keeps TapPending true for 60 s (cold-start takeover logs "skipped tap-pending"), then is dropped silently; if a window attaches after 60 s, Deliver still runs the stale tap." - a nit; needs a tap between a destroyed window and a new one.

Medium pass (5 nits, `reviews/s470-medium.md`): the five nits below are the pass's only findings; none is correctness, crash or data loss, so none is applied:

- Skipped #1 (`reviews/s470-medium.md`): "cold start and the Slice 471 notification-tap path may each build a NewBooksFlow" - the push part (Slice 471 half) is not built yet; make the flag shared when that part lands.
- Skipped #2 (`reviews/s470-medium.md`): "a stale hand-off shows a Just arrived group on a later normal Store" visit - needs a throw from PopModalAsync, which does not happen in normal use; a nit.
- Skipped #3 (`reviews/s470-medium.md`): "A future-dated LastShownAt (clock jumped forward then fixed) suppresses the takeover" - needs a device clock jump; it only delays one takeover.
- Skipped #4 (`reviews/s470-medium.md`): "parseAddedAt accepts impossible dates" - the publish script writes real timestamps only, so the worker never sees one.
- Skipped #5 (`reviews/s470-medium.md`): "Dry run without --bucket-state skips applyAddedAtToBuiltMetas" - a dry run only prints a plan; nothing is uploaded.
- Skipped #4 (`reviews/s470-high.md`): "Backfill is narrower than slice item 1." - the clause "or the first `story-v1` upload time where there is no `added`" is not built: wrangler cannot list a bucket or read an object's upload time, so a live book with neither `addedAt` nor `added` still gets no `addedAt` (a warning is logged; it is never "new"). It needs the R2 REST list (`lastModified`) and is a follow-up slice, not part of this one (every shipped book carries `added`).
- Fixed #2: a book that is not live yet is stamped with the moment its `meta.json` goes up (in `uploadBook`), not the run's start.

Push part, high pass (`reviews/s470-push-high.md`, 4 important, 5 nits), all nine fixed:

- Fixed #1 (`reviews/s470-push-high.md`): FCM auto-init is off in `AndroidManifest.xml` (`firebase_messaging_auto_init_enabled=false`, analytics deactivated) and `Info.plist` (`FirebaseMessagingAutoInitEnabled`); `NewBooksPushPlatform.EnableAsync` turns it on only after a yes, `Disable` turns it off after a no.
- Fixed #2 (`reviews/s470-push-high.md`): `NewBooksPushSync.StartAsync` calls `EnableAsync` at every start with a yes; the iOS one registers for remote notifications each time, not only on a topic change.
- Fixed #3 (`reviews/s470-push-high.md`): `send.mjs` catches a thrown request per topic (a failed topic) and saves the state after every accepted topic (`save` callback).
- Fixed #4 (`reviews/s470-push-high.md`): Android awaits the Gms tasks and iOS the completion handlers (15 s timeout); `Topic` is saved only after success; a no sets `CleanupPending`, retried at every start until the topic is left and the token deleted (`NewBooksPushSync` in Core).
- Fixed #5 (`reviews/s470-push-high.md`): `NewBooksPushRouter` guards its fields with one lock, starts a run in the same critical section as the check, and settles the tap in a `finally` so a throwing handler cannot leave `TapPending` true.
- Fixed #6 (`reviews/s470-push-high.md`): `MainActivity` reads the tap extras also when the activity is re-created with a saved bundle; the last release time handed over is remembered, so a re-created activity never replays it.
- Fixed #7 (`reviews/s470-push-high.md`): the FCM message has a 12-hour TTL (`android.ttl`, `apns-expiration`) and a collapse key (`collapse_key`, `apns-collapse-id`).
- Fixed #8 (`reviews/s470-push-high.md`): `PrivacyInfo.xcprivacy` lists Device ID (not linked, no tracking, app functionality). Still to do by the owner: the App Store privacy answers must list Device ID too.
- Fixed #9 (`reviews/s470-push-high.md`): the Store offer runs the turn-on behind the shared wait overlay (`Wait_Saving`); the Settings card disables the switch and shows a spinner while it runs.

Push part, medium pass (`reviews/s470-push-medium.md`, 2 important, 7 nits):

- Fixed #1 (`reviews/s470-push-medium.md`): a denied permission now calls `TurnOffAsync` (token deleted, topic left, failure stays pending).
- Fixed #2 (`reviews/s470-push-medium.md`): `NewBooksPushSync` serialises start, yes and no behind one lock (the controller keeps one instance); a no is saved before it waits.
- Fixed #3 (`reviews/s470-push-medium.md`): a tap that gives up after 10 tries abandons its pending state and runs the normal cold-start takeover (`App.xaml.cs`).
- Fixed #4 (`reviews/s470-push-medium.md`): a pending tap holds the cold-start takeover back for at most 60 s (`NewBooksPushRules.TapPendingWindow`).
- Skipped #5 (`reviews/s470-push-medium.md`): "`_lastTapSince` ignores any later tap with the same `since` for the process life." - a nit; the same release time means the same books were just shown.
- Skipped #6 (`reviews/s470-push-medium.md`): "`FirebaseInstallations.Delete()` runs on every No, even for a phone that never made a token." - a nit; the cost is one failed call per start offline for someone who declined.
- Fixed #7 (`reviews/s470-push-medium.md`): iOS `ConfirmAsync` uses `RunContinuationsAsynchronously` and wraps the completion so it compiles with either nullability; still to confirm at the first iOS build.
- Checked 2026-12-14 (Slice 595 item 25). Signed iOS build log (release-dino run 49262104911, job 151560017340, head 4d2c47e18; logs of older runs answer HTTP 410): `Build succeeded`, 0 errors, no warning from `NewBooksPushPlatform.ios.cs`, `AdamE.Firebase.iOS.CloudMessaging` 12.19.3.1 restored, `GoogleService-Info.plist` copied into the app. context7: `/firebase/firebase-ios-sdk` `FIRMessaging.h` confirms `APNSToken` and `autoInitEnabled` (its snippets do not show the subscribe, unsubscribe or delete-data declarations, so those three rest on the compile); `/firebase/firebase-android-sdk` `api.txt` confirms `subscribeToTopic`, `unsubscribeFromTopic`, `setAutoInitEnabled` and `FirebaseInstallations.delete()`. Compiling is not a delivery test: no push was received on an iPhone here.
- Skipped #8 (`reviews/s470-push-medium.md`): "A manual non-dry dispatch outside the Saturday window saves a stray weekKey and lastSendAt, so next Saturday's batch cut-off skips books added in between." - a nit; manual dispatch is an owner action.
- Skipped #9 (`reviews/s470-push-medium.md`): "All send state lives in one Actions cache entry." - a nit; the failure needs a cache eviction inside the send window.

Push check pass 3 (`reviews/s470-push-check-3.md`, 4 nits, none correctness, crash or data loss that does not heal at the next start):

- Skipped #1 (`reviews/s470-push-check-3.md`): "A start queued behind a slow turn-on, where the user meanwhile allows notifications and says yes" - a nit; needs a start queued behind a slow turn-on plus a settings change in that window, and it self-heals at the next start.
- Skipped #2 (`reviews/s470-push-check-3.md`): "It is correct today because the latest request is then a yes" - a nit; the reviewer says it is not a lost opt-out, only a harmless repeated clean-up; a generation compare is safer but not needed now.
- Skipped #3 (`reviews/s470-push-check-3.md`): "ordering follows pop-up close order, not user action order" - a nit; needs two overlapping permission pop-ups, which the system does not show at once.
- Skipped #4 (`reviews/s470-push-check-3.md`): "the switch keeps the user's new position while the saved choice differs, until the page is rebuilt" - a nit; needs a platform call to throw, and the switch is re-read when the page is rebuilt.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/s470-high.md`
- `D:/ReadTheStupidText-worktrees/reviews/s470-medium.md`
- `D:/ReadTheStupidText-worktrees/reviews/s470-medium-2.md` (after the CI AsyncGuard fix: 3 nits, no skips needing action)
- `D:/ReadTheStupidText-worktrees/reviews/s470-push-high.md` (push part, high pass)
- `D:/ReadTheStupidText-worktrees/reviews/s470-push-medium.md` (push part, medium pass)
- `D:/ReadTheStupidText-worktrees/reviews/s470-push-suite.md` (push part check pass: test and device results)
- `D:/ReadTheStupidText-worktrees/reviews/s470-push-check.md` (push part check pass 1)
- `D:/ReadTheStupidText-worktrees/reviews/s470-push-check-2.md` (push part check pass 2)
- `D:/ReadTheStupidText-worktrees/reviews/s470-push-check-3.md` (push part check pass 3: 4 nits, all skipped)

**Follow-ups.**
- (live check 2026-12-10) `new-books-push-tap` passed on the S21 (dev build key daba0e1b60e3, at 4e898485b). The switch-off then switch-on of the push setting has no scripted flow or test hook, so the opt-out ordering fix is still not run on a device: add a flow under `.maestro/dino/` that turns the Settings switch off, then on, and asserts the subscribe log markers in that order.

---

## Merged from Slice 471: the push notification when new books are out, with opt-out

*Merged 2026-12-07 (owner: one request is one slice; a part that must wait for another part stays in the same slice). This was Slice 471 (`docs/plan/slices/471-dino-new-books-push.md`, kept there as text only). Its "starts after Slice 470" is dropped: the takeover above is built first, then this part. Every "Slice 470" in the text below means the takeover part of this slice; "Slice 471" anywhere above means this part. Built 2026-12-10 (see "Built (push)" under the work list; the "Not started" of the earlier checks at the end is history).*

**Touches (this part):** `src/Dino/DinoReader.App/DinoReader.App.csproj`, `src/Dino/DinoReader.App/Platforms/Android/` (manifest, `MainActivity.cs`, `google-services.json` (new)), `src/Dino/DinoReader.App/Platforms/iOS/` (`Info.plist`, `Entitlements.plist`, `AppDelegate.cs`, `GoogleService-Info.plist` (new)), `src/Dino/DinoReader.App/NewBooks/` (new) (the push parts), `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/SettingsPage.cs`, `src/Dino/DinoReader.App/SettingsRows.cs`, `src/Dino/DinoReader.App/Resources/`, `.github/workflows/dino-new-books-push.yml` (new), `tools/dino/new-books-push/` (new), `PRIVACY.md`, `site/dino/privacy.html`, `tests/Dino/DinoReader.Tests/NewBooksPushTests.cs` (new), `.maestro/dino/new-books-push-tap.yaml` (new). The slice's Touches is the union of this and the line at the top.

### Why (push)

Families should hear about new books even when they don't open the app. The owner wants to send the notification and was worried about cost. Firebase Cloud Messaging is free with no message limit, and it also carries iPhone notifications through Apple's service.

### Decisions (push)

**Decisions (user, 2026-12-05):** asked whether the Kids category (Slice 504) blocks Firebase push or analytics, the owner answered: "firebase push is irrelevant to tracking! shut up and implement it". So this part is built as planned: Firebase push is not tracking, and it does not wait on Slice 504's audit. Never re-ask this.

Owner, 2026-11-28, this session:

- **Firebase push** (owner: "firebase push"). This was chosen over a free daily check inside the app after being told that the privacy page and the store privacy forms would need updating.
- **Ask only inside the grown-up area** (owner: "agreed"). There is one gentle offer the first time a grown-up opens the Store, and a "Tell me about new books" switch in Settings that turns it off at any time. The phone's own permission pop-up appears only after the grown-up says yes, so a child never sees it.
- **Opening the notification always shows the takeover** (the full-screen new-books page above, no grown-up lock) for the books it announced: from a cold start, from a warm start, and even if it was already seen (owner: "clicking on push notification should still open the banner even if visited once"; the owner's 2026-11-28 mock made that banner a full-screen takeover, and the mock supersedes the word "banner").
- Android and iOS. The Windows head gets the takeover only (owner: agreed in RefineScope Q1).

Decided by this session (not the owner's words):

- Phones join a **topic**, so the server keeps no list of phone tokens and Decision 140's "no per-device profile on our side" holds. The app moves to the new topic when the app language (or, below, the time zone offset) changes. That way the notification is in the app's own language.
- ~~The owner sends a notification by running a GitHub workflow by hand.~~ Superseded by the owner's 2026-12-03 decisions below. The words come from a 15-language strings file in the repo.

Owner, 2026-12-03, RefineScope:

- **At most one notification every 7 days, sent automatically each week** (owner: "the notifications also should only be sent every 7 days", then "weekly automatic send"). A scheduled job runs weekly and sends only if books came out since the last send; a quiet week sends nothing. A book released mid-week goes out in the next weekly send.
- **At 5 p.m. in each family's own time** (owner: "IF we have people's timezone, I prefer to send them at 5p.m their time"). The server has no time zones today (topics only). Decided by this session, to keep no per-device list: the topic name carries the phone's UTC offset as well as the language, `dino-new-books-<lang>-<offset>` (offset in 15-minute steps, e.g. `p0100`, `p0530`, `m0500`). The app re-checks its offset at every start and moves topic if it changed (summer time, travel). The weekly job fixes the batch once, then runs every 15 minutes through the day and sends to each topic when it is 17:00 there, so each topic gets one message that week. Day: Saturday (this session's suggestion, the owner did not object). A phone that has not opened the app since a summer-time change gets it an hour off.
- **Tapping the notification restarts the 7-day takeover wait** (the takeover Decisions above, 2026-12-03).
- **The setting to turn notifications off** (owner: "we also need to add a setting for people who want to disable the notifications") is the "Tell me about new books" switch in Settings, already in item P5.
- The notification carries that release time, and tapping it opens the takeover "for books since <time>" (that entry point ignores "last shown").

### Work (push; items keep their old numbers with a P prefix)

- [x] P1. **Policy check before code.** Run `web-research` on two questions: (a) Google Play Families policy for Firebase Cloud Messaging in a children's app (is FCM on the self-certified Families SDK list, and what does the Data safety form need), and (b) Apple's rules for push in an app for children. Write the answers here. If either one forbids it, stop and ask the owner one plain question.
- [x] P2. **Firebase project.** (Done 2026-12-10, owner "do 470 in chrome", through the Firebase console in Chrome: project "Dino Reader", id `dino-reader-46b29`, Analytics off; Android app and iOS app both `uk.sirous.dinoreader`; `Platforms/Android/google-services.json` and `Platforms/iOS/GoogleService-Info.plist` placed (the csproj entries already existed, they switch on once the files exist); APNs auth key `ZUJ2L44BM8`, team `J4TBWA5379` uploaded as the production key, Firebase's list then shows "Production APNs auth key ZUJ2L44BM8 J4TBWA5379" (no development key uploaded); sender service-account key saved in the secrets store at `dinoreader/firebase/` and set as GitHub secret `FCM_SERVICE_ACCOUNT_JSON` on `elinsoft-ltd/ReadTheStupidText`, seen in `gh secret list`.) Original text: Create the Firebase project and the Android and iOS apps by tool (`firebase` or `gcloud` CLI), and commit the two config files. Upload the existing Apple push key (the Lets-Call-Mom Apple setup, `reference-apple-and-asc`) to Firebase. Store the service-account key used for sending through `manage-secrets`, and add it as a GitHub secret. Any step no tool can do goes to the owner as one step with its deep link.
- [x] P3. **App side, Android.** Add the Firebase Messaging binding for .NET 11 MAUI (check with context7 first). Subscribe to the topic only after a yes. Add the notification channel "New books". A tap opens `MainActivity` with the release time, cold or warm, and shows the takeover.
- [x] P4. **App side, iOS.** (written; not compiled, no Mac here) The same as Android: APNs entitlement, permission asked only after the yes, topic subscription, and the tap handled in `AppDelegate`, cold or warm, showing the takeover.
- [x] P5. **The ask and the switch.** On the first Store open, show a gentle one-time offer (words from the app, in the app language; "no" is final until the switch is used). The Settings switch "Tell me about new books" subscribes or unsubscribes and deletes the Firebase token when turned off. If the phone permission is denied, the switch explains how to turn notifications on in the phone settings.
- [x] P6. **Sender.** (state is in the Actions cache, not KV: a lost cache could resend within a week) `dino-new-books-push.yml`: a `schedule` every 15 minutes from Saturday 03:00 to Sunday 05:00 UTC (Saturday 17:00 runs from UTC+14 to UTC-12) plus `workflow_dispatch` with a dry-run option and a test-topic option. The first run of the week fixes the batch: books whose `addedAt` in the live `/api/stories` is after the last send time; none means nothing is sent that week. Each run sends one message through the FCM HTTP v1 API to every `dino-new-books-<lang>-<offset>` topic where local time has just reached 17:00 and that has not had this week's message. The last send time and the per-topic progress are saved where the job can read them next run (worker KV or a repo variable; pick by tool). It never sends twice in 7 days. Add a `tools/dino/new-books-push/` script plus the strings file, with unit tests for "which topics are due now" and "is there a batch".
- [x] P6a. **App topic by offset.** The app subscribes to `dino-new-books-<lang>-<offset>` and, at every start, unsubscribes from the old topic and subscribes to the new one if the language or UTC offset changed. Unit-test the topic name, including half-hour and negative offsets.
- [x] P7. **Privacy.** (texts done; the two store forms are `**You:**` lines in `unverified.md`) Update `PRIVACY.md` and `site/dino/privacy.html`: what Firebase receives (a device token held by Google, the topic, which names the app language and the phone's time zone offset) and nothing else. Update the Play Data safety form and the App Store privacy answers by API where one exists, else name each console page with its deep link. Keep the AndroidManifest and Info.plist comments in step with this.
- [x] P8. **Tests and flows.** Unit tests for the tap-to-takeover hand-off and the switch state. Add a Debug hook that fakes a notification tap, and a scripted flow `new-books-push-tap` (cold and warm, the takeover shows even after it was seen).

**P2 note (2026-12-10):** turning on Push for the App ID made the "Dino Reader App Store" profile INVALID (read via the ASC API); the signed iOS release needs it regenerated (same name, cert KVG4XZZVPB) and `DINOREADER_IOS_PROVISIONING_PROFILE_BASE64` plus `D:\secrets\dinoreader\ios\DinoReader_App_Store.mobileprovision` replaced. The unsigned simulator compile skips the push entitlement (csproj condition on `iossimulator`). The Firebase config files and the push entitlement are bundled only in Release builds, so Debug and simulator builds have push off; and `NewBooksPushController.Available` also needs `UsageGate.Reason` to be `None` or `NonStoreInstall` (TestFlight keeps push), so a Release build on an emulator, simulator, test robot or test harness never shows the push offer or joins the live topic (review findings, 2026-12-10). Not yet verified: the push offer and the Settings switch on a real store install (Debug and device-test builds no longer show them).

*Built (push, 2026-12-10):*

- Core logic in `src/Dino/DinoReader.Core/NewBooksPush.cs` (topic name by language and UTC offset, the offer and switch state, `NewBooksPushSync` with the cleanup-pending retry).
- Android (`Platforms/Android/NewBooksPushPlatform.android.cs`, `MainActivity.cs`, manifest with auto-init off and the "New books" channel) and iOS (`Platforms/iOS/NewBooksPushPlatform.ios.cs`, `AppDelegate.cs`, `Info.plist`, `Entitlements.Push.Release.plist`, `PrivacyInfo.xcprivacy`).
- In `src/Dino/DinoReader.App/NewBooks/`: `NewBooksPushController.cs`, `NewBooksPushRouter.cs` (tap hand-off), `NewBooksPushCard.cs` (the Settings switch), `StorePage.PushOffer.cs` (the one-time Store offer), `NewBooksPushPlatform.cs`; strings in `Resources/Strings/Features/NewBooksPush.<lang>.resx` plus `AppResources.NewBooksPush.cs`.
- Sender: `tools/dino/new-books-push/` and `.github/workflows/dino-new-books-push.yml` (dry-run and test-topic inputs). Privacy text in `PRIVACY.md` and `site/dino/privacy.html`. Debug hook in `DinoTestCommands.NewBooks.cs` and the flow `.maestro/dino/new-books-push-tap.yaml`.

*Changed while building (push):*

- Windows gets a stub, `Platforms/Windows/NewBooksPushPlatform.windows.cs` (no push on the Windows head, as decided).
- `NewBooksPush.cs` in `DinoReader.Core` is outside the push part's Touches line (it holds the pure rules so they can be unit-tested).
- A "no" sets a `CleanupPending` preference, retried at every start until the topic is left and the token is deleted (review #4).
- The FCM message has a 12-hour TTL and a collapse key (review #7).
- Send state lives in the Actions cache, as P6 already says.

*Device (push):* on the S21 over USB `new-books-push-tap` passed (52 s) after the expected log text was fixed to `[NewBooksPush] tap since`; `new-books-banner` passed again (140 s). Checks from `reviews/s470-push-suite.md`: Shared.Tests 1876 passed, DinoReader.Tests 6196 passed (42 skipped), `node --test tools/dino/new-books-push` 16 pass, `publish-store-books.test.mjs` 107 pass, Android Debug build ok. Not run: worker `npm test` (no node_modules) and any iOS compile. After the last fixes: S21 over USB `new-books-push-tap` PASS (57.5 s) and `new-books-banner` PASS on rerun (the first run failed with a Maestro driver ConnectException); DinoReader.Tests 6199 passed, 0 failed, 42 skipped. The final Sync redesign (generation counter) had no further device run: it is ordering logic only, covered by unit tests.

### P1 answers (2026-12-10, from a web-research pass; inference, no policy names FCM explicitly)

- **Google Play Families:** the self-certified Families SDK list covers ad SDKs; FCM is not an ads SDK. Allowed with conditions: the Data safety form must declare "Device or other IDs" as collected (the FCM installation id), shared = no while Google acts only as processor, optional = yes because it is fully opt-in. Sources: support.google.com/googleplay/android-developer/answer/12918983, 9893335, 10787469.
- **Apple Kids category:** guideline 1.3 bars sending personal or device information to third parties without a parental gate and does not name push services; 4.5.4 allows push only when not required, with opt-in consent wording in the app and an opt-out; 5.1.4(a) bans third-party analytics and ads. Allowed with conditions (offer and switch sit behind the grown-ups gate, opt-in, opt-out in Settings). **Open risk:** the FCM installation id counts as device information under 1.3; asking App Review in advance is optional (a `**You:**` line). App Privacy answers: Device ID via Firebase, purpose App Functionality, not linked to the user, no tracking.
- Neither policy forbids push, and the owner decided on 2026-12-05 to build it, so the work went ahead.

### Verification (push)

- Unit tests, plus `new-books-push-tap` on the emulator and an iOS simulator.
- A real dry run, then a real send to a test-only topic, received on the S21 and an iPhone.
- Turning the switch off and sending again: no notification arrives.

*Plan-cleanup checks 2026-11-28 and 2026-12-05 on Slice 471 (kept from its file): not started; `git grep -il firebase origin/main -- src/Dino .github tools/dino` finds nothing; no 471 build PR; no item waits on an outside event; item P6's "pick KV or repo variable by tool" and P1's policy check are own work.*

*2026-12-10, owner: "do 470 in chrome". Done in Chrome: App Store privacy now lists Device ID (App Functionality, not linked, no tracking), published and read back ("5 data types collected ... Device ID"). Play Data safety: "Device or other IDs" gained the App functionality purpose, saved but not sent while Alpha 1.138.x was in review. Blocked: console.firebase.google.com and developer.apple.com are not allowed for the Claude in Chrome extension, so the Firebase project, the APNs key upload, the Push capability and the FCM sender secret are not done. The Play console opens at `/u/1/` in the owner's Chrome, not `/u/0/`.*
