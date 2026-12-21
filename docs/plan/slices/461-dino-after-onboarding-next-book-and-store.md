# Slice 461 — Dino: after onboarding a new parent sees a book to play, and the store doesn't look empty
**Product:** Dino
- Final design (2026-12-09): every read of the store account on the Store tab (first load, silent Appearing refresh, Restore, redeem) goes through ONE `StorePriceCoordinator` (`StorePriceCoordinator.cs`, on `SharedLookup`). Restore and redeem are exclusive reads; the coordinator frees the exclusive queue at the 120 s cap (`ExclusiveReadTimeout`), the timed-out call runs on detached, and `BookPurchases.RestoreAsync` merges its late answer whatever page is showing. `RefreshAsync` returns Busy behind an exclusive read, and the page then shows the free list with no offline notice. The page guard spans the exclusive read up to its cap. The highlight ends by an event on any book open (`HighlightEndListener` is held weakly). `FirstPlayable` skips books with no pages.

*Plan-cleanup check 2026-11-28: keep open, nothing built yet. Slice 453 is built (plan.md row 453, PR #1390), so the start condition is met. No highlight-first-book, large Play or free-first store ordering code exists on origin/main (git grep of GalleryPage, StorePage, OnboardingSteps.Route). The post-release Ninjalog share check is moved out of this slice as a Watch line (it waits on a release reaching users).*

*Plan-cleanup check 2026-12-05: keep open, items 1-5 still unbuilt. `git grep` of origin/main src/Dino for highlight-first-book, free-first store order and an onboarding_done shelf event finds nothing; the last commits on StorePage, GalleryPage and OnboardingSteps.Route are Slices 504, 425, 465 and 455, none of them this work. The German free-book question is answered (no, see Decisions 2026-12-05), so nothing waits on the owner. The post-release Ninjalog share Watch (Verification bullet) stays outside the slice and is already a Watch line in plan.md Outstanding work.*

*Built 2026-12-09 (items 2-5), merged as PR #1649 (ee8bd41d8). Item 1's device audit (fresh German/English install) was not run and moved to `docs/plan/unverified.md` (2026-12-09). Checked on the S21 2026-12-09 (flows below); not checked on iOS or the Windows VM.*
*Plan-cleanup check 2026-12-08: keep open, items 1-5 still unbuilt on origin/main (git grep of src/Dino for onboarding_done, highlight-first, free-first finds nothing; last commits on StorePage/GalleryPage are Slices 403 and 517). Draft claim PR #1649 (feat/s461) is open; local commit a9fca304e holds unreviewed WIP, not pushed. Nothing waits on an outside event; the post-release Ninjalog share stays a Watch line in plan.md Outstanding work.*

*Plan-cleanup check 2026-12-09: keep open, items 1-5 still unbuilt on origin/main (git grep of src/Dino for onboarding_done, highlight-first, free-first finds only an unrelated VoiceCaster line; last commits on StorePage/GalleryPage/OnboardingSteps.Route are Slices 403, 504, 517). Draft PR #1649 (feat/s461) is still OPEN, not merged. Nothing waits on an outside event; the post-release Ninjalog share stays the Watch line in plan.md Outstanding work (not yet due: nothing shipped).*

*Final post-release read 2026-12-21 (plan-cleanup, `dino_usage` SQL API, production dataset, `blob18='first'`, `blob6>='1.138.0'`, since 2026-12-09): 21 first-launch sessions with `intro_ended` (the 15-session threshold is met); 17 of 21 (81%) opened a book (`book_opened`) within 120 s of `intro_ended`, against the baseline 15 of 21 (71%): at or above the baseline, no fix needed. The "leaves right after `corner_store`" share (baseline 5 of 9) was not recomputed (the read was cut short by a tool guard); it does not hold this slice. The Watch line is dropped.*

*Post-release read 2026-12-13 (plan-cleanup, `dino_usage` via the SQL API, production dataset only, version >= 1.138.0, `blob18='first'`): the baseline's `onboarding_done` is not an event name in the data; `intro_ended` (detail `finished`) is the end of the intro. Of 20 first-launch sessions with `intro_ended` since 2026-12-09 16:00Z only 4 ran 1.138.0 or newer (the rest are 1.136.x, which has no highlight). Those 4 (sessions 6c5ee791, 61ff4d06, 6b8f4f42, cfd20eb0; iOS 1.138.1, Android 1.139.5 and 1.138.3, Windows 1.138.0): 4 of 4 opened a book within 120 s of `intro_ended` (2 to 6 s later, origin `shelf`); 3 of the 4 did it by tapping `shelf:play` (the highlight Play), 1 by `shelf:book`. 1 of 4 reached `corner_store` (cfd20eb0, downloaded 8 books, did not leave); 0 of 4 left right after it. Baseline: 15 of 21 and 5 of 9. The sample is too small to call a change; re-read when at least 15 first-launch sessions on >= 1.138.0 exist. No fix needed from this read.*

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
- [ ] 1. (NOT run: the device part, a German then English fresh install audit on Android and Windows, was not done; the box stays unticked; the device part moved to `docs/plan/unverified.md`, Slice 461 block. Code-level part done 2026-12-08, from `content/dino/*`: all 18 book folders have `translations/de.json` and a non-empty `audio/de/` folder (77 to 345 German audio files per book, the fewest in `gol-baghali-cat`), so no book lacks German text or audio on disk. Whether each page is covered and plays on a device is not checked; the device part below is still open.) Check a fresh install in German, then English, on Android and Windows, with scripted flows and screenshots. Look at the shelf after the intro, the corner store (prices loading, prices failed, offline) and Restore with nothing bought. Count which books have German text and German audio. Write the findings into this file.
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

- Review 2 rounds (`reviews/s461-medium-5.md` to `reviews/s461-medium-13.md`) drove the redesign into `StorePriceCoordinator` (see Final design above); the builder fixed each round's findings. This update-docs run read only the last file, not rounds 5-13, so their per-finding outcomes are not recorded here.
- review read: D:/ReadTheStupidText-worktrees/reviews/s461-medium-14.md findings 0/0 "Clean, 0 findings. Reviewed worktree: D:/ReadTheStupidText-worktrees/s461" (round 14 of review 2 is clean; it has no numbered findings).
- Tests 2026-12-09: Dino.Tests 5849 pass, 0 fail; Shared.Tests 1813 pass.
- Device 2026-12-09, S21: flows `after-onboarding-shelf-store`, `store-restore`, `store-server-errors`, `paid-books` and `settings-books-and-buying` all PASS.

#### Review 13 outcomes (`reviews/s461-medium-13.md`; checked 2026-12-14 against merge `ab702cfa9`, Slice 595 item 12)
- #1 fixed: the exclusive queue is freed when the read ends or its 120 s cap passes (`StorePriceCoordinator.ReadExclusiveAsync`, `finally { mine.SetResult(); }`).
- #2 fixed: a refresh during a Restore or redeem returns `LookupResult.Busy` at once; it neither queues behind it (up to 120 s) nor shows the offline notice.
- #3 fixed for Restore, one part left: after the cap no offline notice shows (the step is "wait for the late answer"), and a second Restore queues behind the first store call in `BookPurchases` (`_gate` around every read), so two restores never overlap. Left as is: `BookPurchases.BuyAsync` does not take that gate, so Buy can be tapped while a Restore that passed its cap is still open in the store.
- #4 fixed: after a redeem only a failed read shows the offline notice; a timed-out one plans the rows from its late answer.
- #5 fixed: a late Restore answer is kept by the purchases service and the rows are planned again; only the put-on-shelf step is skipped for a tab that was left.
- #6 fixed: the highlight passes over a book with no pages (`item.Story.Pages.Count > 0`).
- #7 fixed: `HighlightEndListener` holds the page weakly and unsubscribes (`GalleryPage.xaml.cs`).
- #8 fixed: a late end does not replan under a newer lookup, and a throwing callback is caught (`SharedLookup.ObserveLateEndAsync`).
- #9 fixed: the gap test now holds the first read and the restore open. #10 fixed: the test reads the load path only.
- #11 (nit) not fixed: `TheNextBookHighlight_EndsOnlyAfterTheReaderOpened` is still a source grep whose negative line matches only the old comment text.
- #12 fixed: the waits are bounded and long enough for the cap they test.
- #13 (nit) partly fixed: the overlap case (late answer under a newer read) has its own test; nothing pins that `SentenceJoin` takes a two-letter code.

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
- [phone-android] A real-store timeout and a late Restore (the 120 s cap, the detached call merging its answer) on a real Play account.
- [phone-android] Redeem a code on a device.
- [phone-ios] iOS build and simulator run of the same changes (iOS is not compiled here).
- [vm] The same checks on the Windows VM.
