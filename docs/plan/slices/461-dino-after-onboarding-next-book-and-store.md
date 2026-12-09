# Slice 461 — Dino: after onboarding a new parent sees a book to play, and the store doesn't look empty
**Product:** Dino
- resume: (night 2026-12-09, session 777db074) StorePriceCoordinator redesign built; round 9-11 findings fixed (restore/redeem bounded at 120 s by `ExclusiveReadTimeout`, replan after a failed refresh, LockClock parentheses); Dino 5844 and Shared 1813 tests pass, windows and android build, flows after-onboarding-shelf-store, store-restore and store-server-errors PASS on the S21 (flows store-restore, store-server-errors, paid-books, settings-books-and-buying updated for the free-books sentence and free-first order). Review 2 round 12 (`reviews\s461-medium-12.md`) is NOT clean, two trade-off findings around the timeouts: (1) StorePriceCoordinator.cs:41 a queued price refresh waits up to 120 s behind an exclusive read, past the 25 s cap; (2) StorePage.xaml.cs:1450 a 120 s timeout during a store sign-in sheet shows offline, drops the late Restore result (bought books miss the shelf) and a second Restore can start beside it. Next: let a timed-out exclusive read run to completion and apply its late result instead of dropping it; the price refresh must not queue behind an exclusive read (show the free list at once); block a second Restore while one is in flight; then ONE final review 2, checks and ship. Not verified on a device: Store tab not blocking on return, banner hiding on open, Checking-prices overlay, real-store timeout, redeem, German/English install audit, iOS/Windows VM.

- Redesign done 2026-12-09 (after review 2 round 9): every read of the store account on the Store tab (first load, silent Appearing refresh, Restore, redeem) goes through ONE `StorePriceCoordinator` (`StorePriceCoordinator.cs`, on `SharedLookup`) with one replan path; Restore and redeem are exclusive reads that wait behind a running refresh, a restore after an Appearing refresh awaits it, the highlight ends by an event on any open, FirstPlayable skips books with no pages. Tests: `StorePriceCoordinatorTests`; Dino 5838 pass, Shared 1813 pass, windows and android build. Still to do: rerun review 2 and the flow `after-onboarding-shelf-store`. Not verified on a device: Store tab not blocking on return, banner hiding on open, the Checking-prices overlay, real-store timeout, German/English install audit, iOS/Windows VM.
- resume (older): (2026-12-09) the four round-7 fixes below are DONE (uncommitted): SharedLookup detaches a timed-out lookup with a generation counter (no abandoned-lookup block; StartAfterRunning always reads afresh), StoryActions.ReadAsync clears the highlight on any book open, the Store Appearing refresh joins the lookup silently (no overlay); tests in SharedLookupTests, 5869 Dino tests pass, windows and android build. Still to do: rerun review 2, then the flow. Older note follows.
- resume: (night 2026-12-08/09, session 2d884dac) merged origin/main into the branch, rebuilt the price wait on one `SharedLookup` (SharedLookup.cs, 25 s timeout), fixed medium-6 findings 1-3 (commit 547fc7859). Device flow `after-onboarding-shelf-store` PASSES on the S21, Dino tests 5867 pass (0 failed), app builds for windows and android. Review 2 round 7 (`reviews\s461-medium-7.md`) is still NOT clean: (1) SharedLookup.cs:26 a hung timed-out lookup blocks every later lookup (my own abandoned-lookup rule); (2) SharedLookup.cs:41 StartAfterRunning after redeem returns TimedOut with no fresh read while one hangs; (3) GalleryPage.xaml.cs:1805 highlight ends only in ReadFromShelfAsync (resume/deep link/keyboard opens leave the banner); (4) StorePage.xaml.cs:676 the Appearing price refresh holds the non-cancellable overlay up to 25 s on every Store visit. Next: drop the abandoned-lookup block (a timed-out lookup is detached; a new one may start, the late result is ignored by a generation counter), make the Appearing refresh silent (no overlay), end the highlight on any book open (hook the single open-book path, not ReadFromShelfAsync), then rerun review 2, checks and the flow. Still not verified: the Checking-prices overlay, Cancel/Try again and offline notice (no Debug hook slows the pretend store's price lookup), item 1 German/English install audit, iOS/Windows VM checks, item 2 `ui` event (outside Touches).
- resume: (feedback loop 2026-12-08-0824) worktree `D:\ReadTheStupidText-worktrees\s461` held 25 uncommitted changed files from 2026-12-07 14:31-14:51 (GalleryPage, OnboardingSteps.Route, every AppResources resx, BookAccess, UiUsageTests); the claim session died before committing. They are saved, unreviewed, as local commit a9fca304e on `feat/s461` (not pushed) and the worktree is locked. The next session continues from that commit: check it against items 1-5, then the full gate.

*Plan-cleanup check 2026-11-28: keep open, nothing built yet. Slice 453 is built (plan.md row 453, PR #1390), so the start condition is met. No highlight-first-book, large Play or free-first store ordering code exists on origin/main (git grep of GalleryPage, StorePage, OnboardingSteps.Route). The post-release Ninjalog share check is moved out of this slice as a Watch line (it waits on a release reaching users).*

*Plan-cleanup check 2026-12-05: keep open, items 1-5 still unbuilt. `git grep` of origin/main src/Dino for highlight-first-book, free-first store order and an onboarding_done shelf event finds nothing; the last commits on StorePage, GalleryPage and OnboardingSteps.Route are Slices 504, 425, 465 and 455, none of them this work. The German free-book question is answered (no, see Decisions 2026-12-05), so nothing waits on the owner. The post-release Ninjalog share Watch (Verification bullet) stays outside the slice and is already a Watch line in plan.md Outstanding work.*

*Built 2026-12-07 (items 2-5), draft PR, not merged. Item 1 (fresh German/English install check) is not done: it needs a device. Not yet verified on any device or the Windows VM.*
*Plan-cleanup check 2026-12-08: keep open, items 1-5 still unbuilt on origin/main (git grep of src/Dino for onboarding_done, highlight-first, free-first finds nothing; last commits on StorePage/GalleryPage are Slices 403 and 517). Draft claim PR #1649 (feat/s461) is open; local commit a9fca304e holds unreviewed WIP, not pushed. Nothing waits on an outside event; the post-release Ninjalog share stays a Watch line in plan.md Outstanding work.*

*Plan-cleanup check 2026-12-09: keep open, items 1-5 still unbuilt on origin/main (git grep of src/Dino for onboarding_done, highlight-first, free-first finds only an unrelated VoiceCaster line; last commits on StorePage/GalleryPage/OnboardingSteps.Route are Slices 403, 504, 517). Draft PR #1649 (feat/s461) is still OPEN, not merged. Nothing waits on an outside event; the post-release Ninjalog share stays the Watch line in plan.md Outstanding work (not yet due: nothing shipped).*

*Planned 2026-11-27 from the 2026-11-26 usage analysis (Ninjalog `ashkan-sirous/dino-book-reader`, index `dino_usage`, 19-26 Nov).*

**Starts after:** [Slice 453](453-dino-first-books-cancelled-load-copy.md) (both edit `AppResources*.resx`).

**Touches:** `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/OnboardingSteps.Route.cs`, `src/Dino/DinoReader.Core/BookAccess.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `tests/Dino/DinoReader.Tests/**`, `docs/analytics/dino-session-queries.md`

**Why:**
- Of the real finishers on 1.136, 12 went through the parent gate and 9 reached `corner_store`. 4 kept using the app. 5 left shortly after (3 Germany, 1 Belgium, 1 UK).
- Two German users tapped `corner_store:restore` on a fresh install, and one also tried filter and download. The sessions are `53522bc72ec26a72b415c962ba04b8d5`, `1f6aa8fea0499cf2f5aaf255b99217dd`, `e9886e1de9a8a4c2cb83955cabf2aabd`, `7c1ca4452a8226e41d912b56754da9bd` and `97bef124343b4c07ff13f65e2bdc5106`.
- 6 of 21 finishers left within about a minute of the intro ending without opening a book.
- This is inferred from tap sequences, not proven.
- From the code (origin/main, 2026-11-27):
  - Four books are free: The Lion and the Mouse, X Marks the Treasure!, The Gingerbread Man and The Three Little Pigs.
  - The first-run picker offers only those, needs 2 ticked, and starts with The Three Little Pigs ticked (`BookAccess.cs:249`). So a new shelf holds 2 to 4 books, and 12 of the 16 books are sold.
  - Restore with nothing to restore shows a "nothing bought" line naming the store account, with a redeem action (`StorePage.xaml.cs:1230-1258`).
  - Whether every book has German text and audio isn't verified: the `de` keys exist, but that alone isn't proof.

**Decisions (owner, 2026-11-27: "3- ok"):**
- After the intro the app lands on the shelf with the first downloaded book highlighted and a clear Play button.
- The store lists free books first and shows a loading state for prices instead of empty slots.
- Prices and the free list stay as they are. Changing either is the owner's call, asked first.
- **Decision (Start pass 2026-11-27, obvious choice):** the "one more free German book?" question is asked only after item 1's finding is written; the night changes no prices and no free list.

**Decisions (user, 2026-12-05):** the owner answered the German free-book question: no extra free German book; keep the current free set. Nothing is open for the owner here any more.

~~**Open for the owner:** after item 1, if the German shelf turns out thin, should one more German-language book be made free?~~ Answered 2026-12-05 above: no.

**Work:**
- [ ] 1. (Code-level part done 2026-12-08, from `content/dino/*`: all 18 book folders have `translations/de.json` and a non-empty `audio/de/` folder (77 to 345 German audio files per book, the fewest in `gol-baghali-cat`), so no book lacks German text or audio on disk. Whether each page is covered and plays on a device is not checked; the device part below is still open.) Check a fresh install in German, then English, on Android and Windows, with scripted flows and screenshots. Look at the shelf after the intro, the corner store (prices loading, prices failed, offline) and Restore with nothing bought. Count which books have German text and German audio. Write the findings into this file.
- [x] 2. End of the intro: land on the shelf with the first downloaded book highlighted and a large Play button. Built: `GalleryPage.xaml.cs` shows a banner with the first readable book's cover and Play after onboarding (`OnboardingShelfHighlight`, armed in `OnboardingSteps.Route.cs`). The "log it as a `ui` event" part is NOT built: `worker/events.ts` and `UiUsage.cs` are outside Touches. The existing tap `shelf:play` plus `intro_ended` can count it (see `docs/analytics/dino-session-queries.md`); a real `ui` event is a follow-up.
- [x] 3. Corner store: free books first (`BookAccess.FreeFirst`), a cancellable "Checking prices…" wait (`Wait_CheckingPrices`) while prices load (over 500 ms), and the existing offline notice when prices fail. Nothing shows as an empty slot.
- [x] 4. Restore on a fresh install: keep the current "nothing bought" message, and add a line pointing back to the free books on the shelf (`Store_NothingBought_FreeBooks`, joined by `NothingFoundMessage` via `SentenceJoin`). The text is composed in the UI. The backend returns only the state.
- [x] 5. iOS gets the same changes as Android (both are the MAUI app). Windows too. Shared MAUI code with no platform `#if`; strings in all 15 resx; iOS is not compiled here.

**Verification:**
- Unit tests for the store ordering and for the loading and failed states.
- Scripted device flows on Android, iOS and the Windows VM show the shelf highlight and the store order on a fresh install.
- (Moved to a Watch line 2026-11-28, not slice work) Ninjalog, after release, for first-launch real sessions that finished the intro: the share that opens a book within 2 minutes (`index=dino_usage event=book_opened` within 120 s of `onboarding_done`, by session), against the 19-26 Nov baseline of 15 of 21. Also the share that leaves right after `corner_store`, against 5 of 9.

*Changed while building:* the `ui` event of item 2 is not added (outside Touches); `AppResources.cs` (outside Touches) was edited for the typed accessors of the two new strings. Suite: DinoReader.Tests 5808 succeeded, 0 failed; build 0 errors; hygiene scripts exit 0 (`reviews/s461-suite.md`).

#### From review
- review read: D:/ReadTheStupidText-worktrees/reviews/s461-high.md findings 8/8 "Failure: a parent with a stalled Play or App Store connection opens the Store tab"
- review read: D:/ReadTheStupidText-worktrees/reviews/s461-medium.md findings 6/6 "The highlight is cleared only on a cover tap, the corner read and the banner's Play."
- review read: D:/ReadTheStupidText-worktrees/reviews/s461-check.md findings 6/6 "RefreshPricesAsync disposes `both` while `work` may still run after Cancel"
- High: #1-#5, #7, #8 fixed (price wait cancellable, Play pill labelled, cover reload guarded, Play text refreshed, more tests, ja/zh sentence join, comments). Medium: #1, #2, #4, #6 fixed. Check pass: 6 nits/minor, none fixed, all recorded under *Follow-ups* below.
- Skipped #6 (`reviews/s461-high.md`): "The file says only "In progress"." - the item ticks and notes are written by the update-docs step later, not by code fixes.
- Skipped #3 (`reviews/s461-medium.md`): "`ApplyNextBookBanner(booksTab)` needs `_mode.Tab == CornerTab.Books`." - unconfirmed nit; the builder's report and the slice settle the banner's placement, no evidence of a defect.
- Skipped #5 (`reviews/s461-medium.md`): "`SentenceJoin` keeps a hard-coded `["ja","zh"]` list in Core, user-facing-copy logic outside resources." - SentenceJoin is a pure rule in Core and a two-language list is the smallest correct form; no locale service exists in Core.

- Review 2 (`reviews/s461-high-2.md`): #1-#6 and #9 fixed (#1 by correcting the doc query; the "highlight shown" `ui` event is the follow-up below). #5: the queued restore was already handled (`TakeRestoreRequest` shows the offline notice and does not restore while `_loaded` is false); Try again now sets `_loaded`. The cancelled wait still shows the existing "offline" view (no new string).
- Skipped #7 (`reviews/s461-high-2.md`): "`ShowItemsAsync` is about 35 lines and does several things (price wait, reorder, build rows, log, cover fetch)." - style nit, no behaviour fault; the extra `WaitStage.GettingFile` counts are a known doc caveat.
- Skipped #8 (`reviews/s461-high-2.md`): "Two tests assert literal source text, one with CRLF and tab layout." - style nit; the CRLF test was made whitespace-tolerant, behavioural tests need the App project which tests cannot reference.
- Review 3 (`reviews/s461-medium-2.md`): #1 fixed (a Try again no longer joins a lookup whose wait was cancelled; it starts a fresh one).
- Skipped #2 (`reviews/s461-medium-2.md`): "src/Dino/DinoReader.App/GalleryPage.xaml.cs:1803-1811, nit: highlight cleared only through ReadFromShelfAsync." - nit; the other routes live in `StoryActions.cs`, outside Touches (already under Follow-ups).
- Skipped #3 (`reviews/s461-medium-2.md`): "src/Dino/DinoReader.App/GalleryPage.xaml.cs:1805-1807, nit: reader-opened inferred from navigation stack depth." - nit; every head pushes the reader, and `ReadAsync` is outside Touches.
- Skipped #4 (`reviews/s461-medium-2.md`): "tests/Dino/DinoReader.Tests/StoreFreeFirstTests.cs:74-93, nit: two tests assert exact source text." - nit; already skipped as #8 of `reviews/s461-high-2.md`, the App project cannot be referenced by tests.
- Review 4 (`reviews/s461-medium-3.md`): #1, #2, #3, #5, #6 fixed by one redesign of the price lookup in `StorePage.xaml.cs` (one lookup at a time in `_priceWork`, Cancel only abandons the wait, only leaving the page cancels the lookup, a lookup of a left page is replaced, a lookup that finishes in the Cancel tick keeps its prices) and Try again now takes the `_loading` guard. #4 not asked for this round.
- Review 5 (`reviews/s461-medium-4.md`): #1-#6 fixed by replacing the lookup machinery: one `_priceTask` (UI thread only, Purchases.RefreshAsync with no token, cleared by its own await continuation, faults reported as `FallbackArea.Store`), a separate wait (`WaitForPricesAsync`) that ends on finish, Cancel or leaving the page, and `RunLoadAsync` so a load whose page was left no longer blocks the next appearance. Runtime change: a lookup fault shows the offline view; re-run the Store device check.
- Skipped #7 (`reviews/s461-medium-4.md`): "GalleryPage.xaml.cs:1778 (low): ReadFromShelfAsync ends the highlight only if NavigationStack.Count grew; another open path leaves the Play banner up." - nit, already skipped as #3 of `reviews/s461-medium-2.md`; `ReadAsync` is outside this slice's Touches.

#### Follow-ups (from `reviews/s461-check.md`, not fixed)
- A "highlight shown" `ui` event needs `worker/events.ts` and `UiUsage.cs` (outside Touches); until then the share is read from `tap shelf:play` plus `corner_books:play` (docs/analytics/dino-session-queries.md).
- `RefreshPricesAsync` disposes its cancellation sources while the lookup task can still fault unobserved after Cancel (Android ignores its token): keep them alive until the work ends and observe `work.Exception`.
- `NothingFoundMessage` joins with `CurrentUICulture`, not `AppResources.Culture`: pass `AppResources.Culture.TwoLetterISOLanguageName`.
- The highlight ends after `ReadFromShelfAsync` even if nothing opened (a lapsed book), and is not cleared when a book opens by another route (`StoryActions.cs`, outside Touches).
- The banner is armed before `ReplaceRoot`; unconfirmed that a reused Gallery re-runs `ApplyShelfBanners`.
- Two tests in `StoreFreeFirstTests.cs` assert source text with literal CRLF/tab layout: fragile.
- A cancelled price wait leaves `_loaded` false, but a queued restore request still runs against empty rows and shows "Nothing found".
- Item 2's `ui` event (`worker/events.ts`, `UiUsage.cs`) if counting by `shelf:play` + `intro_ended` is not enough.

#### Not yet verified
- [phone-android] Item 1: a fresh German, then English, install shows the shelf highlight and a free-first store; count which books have German text and audio (item 1 is not done).
- [phone-android] The highlight's Play opens the book; Cancel on the "Checking prices…" wait stops the wait and shows the offline view.
- [phone-ios] The same checks on an iPhone (iOS is not compiled here).
- [vm] The same checks on Windows.
