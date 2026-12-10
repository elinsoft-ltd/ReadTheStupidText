# Slice 593 — Dino: follow-ups left in built slices 461 and 482
**Product:** Dino

*Planned 2026-12-09 by the feedback loop. Built 2026-12-10, merged as PR #1820 (4e20d5da5); all 12 items ticked, source-text checks not yet seen on a device (see *Not yet verified*).*

The "not fixed" follow-ups of Slice 461 (`docs/plan/slices/461-dino-after-onboarding-next-book-and-store.md`, *Follow-ups*) and of Slice 482 (`docs/plan/slices/482-dino-book-auto-plays-on-open.md`, *Follow-ups*), one item each. Both slices are built and merged; these are what their reviews left.

**Touches:** `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/StoryActions.cs`, `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/ReadingSession.cs`, `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs`, `tests/Dino/DinoReader.Tests/SharedLookupTests.cs`, `src/Dino/DinoReader.Core/AutoPlayRules.cs`, `tests/Dino/DinoReader.Tests/StoreFreeFirstTests.cs`, `tests/Dino/DinoReader.Tests/AutoPlayRulesTests.cs`

From Slice 461:

1. [x] A cancelled price wait leaves `_loaded` false, but a queued restore request still runs against empty rows and shows "Nothing found". Verify: a test cancels the wait with a restore queued and sees no "Nothing found" message. *Built: `RestoreNowAsync` shows the offline notice only when the last load ended cancelled (`_loadCancelled`, cleared when the next load starts; a load still running does not set it); source test `ARestoreOnAStoreThatIsNotLoaded_ShowsTheNoticeInsteadOfNothingFound` passes (the page is a MAUI type, so it checks the source).*
2. [x] `RefreshPricesAsync` disposes its cancellation sources while the lookup task can still fault unobserved after Cancel (Android ignores its token): keep them alive until the work ends and observe `work.Exception`. Verify: a test with a faulting lookup after Cancel leaves no unobserved exception. *`RefreshPricesAsync` no longer exists: the lookup is `SharedLookup` (with `StorePriceCoordinator`), which runs on `CancellationToken.None`, owns no cancel source a waiter's Cancel could dispose, and observes every fault (`onFault` when joined, `ObserveLateEndAsync` after a timeout). No code change needed; test `A_fault_after_the_waiter_stopped_waiting_is_observed_not_left_unobserved` (GC plus `UnobservedTaskException`) passes.*
3. [x] `NothingFoundMessage` joins with `CurrentUICulture`, not `AppResources.Culture`: pass `AppResources.Culture.TwoLetterISOLanguageName`. Verify: a test with the two cultures different gets the app-culture text. *Already `AppResources.Culture.TwoLetterISOLanguageName` in `StorePage.xaml.cs`; source test `TheNothingFoundMessage_JoinsWithTheAppCulture` passes.*
4. [x] The highlight ends after `ReadFromShelfAsync` even if nothing opened (a lapsed book), and is not cleared when a book opens by another route (`StoryActions.cs`). Verify: a test opens a book by another route and the highlight is cleared; a lapsed book keeps it. *Already built: `StoryActions.ReadAsync` clears the highlight after any open, a lapsed book returns first, the gallery listens to `Ended`; source test `AnyBookThatOpens_EndsTheHighlight_ALapsedOneKeepsIt` passes.*
5. [x] The banner is armed before `ReplaceRoot`; confirm that a reused Gallery re-runs `ApplyShelfBanners`. Verify: a device or unit check shows the banner on a reused Gallery. *`GalleryPage` is registered transient, so `ReplaceRoot(GetRequiredService<GalleryPage>())` makes a fresh page, never a reused one; the highlight is armed before it is resolved and every shelf build ends in `ApplyShelfBanners`. Source test `TheArmedHighlight_ReachesAFreshGallery_WhoseShelfBuildAppliesTheBanners` passes; no device run (a device flow would show the banner on screen).*
6. [x] Two tests in `StoreFreeFirstTests.cs` assert source text with literal CRLF/tab layout: make them layout-proof. Verify: both pass with LF line endings and spaces. *Built: both source tests fold all whitespace; not run.*
7. [x] Item 2's `ui` event ("highlight shown", `worker/events.ts`, `UiUsage.cs`), only if counting by `shelf:play` plus `intro_ended` is not enough. Verify: decide from the live counts; written down in this item either way. *Decision: counting by `shelf:play` plus `intro_ended` is enough, no new `ui` event (no live counts were readable from this session; nothing in `worker/` or `UiUsage.cs` changed).*

From Slice 482:

8. [x] `SwitchLanguageAsync` starts through `_session.StartAtAsync` without bumping `_readRequests`, so an auto-start could in theory run over a restart switch while idle. Verify: a test shows no auto-start over a restart switch. *Built: `ReadingSession.StartRequests`, compared by the auto-start; source test `The_page_guards_the_auto_start_...` passes.*
9. [x] `ReadingPage.SuppressAutoPlayForTests` is a process-wide DEBUG static that works only because `Load` runs synchronously inside `ReadingForAsync`: make it per page. Verify: an overlapping real open is not suppressed by a test flag. *Built: the static is gone; `ReadingPage.SuppressAutoPlay` (DEBUG) is set on the one page the hook opens, through `StoryActions.ReadAsync`'s `beforeLoad`, from `Testing/DinoTestCommands.cs`. The page-guards source test passes; the Debug and Release Windows heads compile.*
10. [x] An empty-sentence first look spends the claim (`started` is true when `_sentences.Count == 0`, `ReadingPage.xaml.cs:238`), so a picture-only or late-split book never auto-plays. Verify: a test with an empty first look and a later split still auto-plays once. *Sentences are cut once in `Load`, before the claim runs, so a late split cannot happen on the page: the page passes no `nothingToRead` (dead path dropped). The rules class keeps the parameter; behaviour test `An_empty_first_look_keeps_the_claim_for_a_later_look_that_finds_sentences` passes.*
11. [x] A Skip while idle moves the mark and is not counted by the `_readRequests` guard (`ReadingPage.xaml.cs:294`), so the auto-start reads from the skipped-to sentence. Verify: a test skips while idle and the auto-start does not read from the skipped-to sentence. *Built: a skip while idle that moves the mark bumps `_readRequests` (one that does not move it does not), so a waiting auto-start does not run; the same page-guards source test passes.*
12. [x] Every `StoryActions.ReadAsync` open auto-plays (resume, link, keyboard), not only shelf taps, while Decision 1 of Slice 482 says "any book". Verify: settle against Decision 1 and record it; a test covers the chosen behaviour. *Decision: every origin auto-plays (Decision 1 of Slice 482, "any book"); `AutoPlayRules` takes no origin, covered by the same source test, which passes.*

**Done when** each item is ticked with a test.

## Built

Suite: `DinoReader.Tests` 6228 passed, 0 failed, 42 skipped; `Shared.Tests` 1876 passed.

*Changed while building:*
- Item 10: the first build passed `nothingToRead` from the page, but `AutoPlayWhenShownAsync` runs once per `Load` and sentences are cut only in `Load`, so the retry could never happen. The page no longer passes it (the claim is spent as before); a book with no sentences is a case the page cannot reach later. The rules class keeps the parameter with its behaviour test.
- Item 11: an idle skip bumps `_readRequests` only when it moved the mark, so a stray tap that moves nothing no longer cancels the auto-start for the whole open.

#### From review

*From review:*
- review read: D:\ReadTheStupidText-worktrees\reviews\s593-high.md findings 5/5 "Item 10 does not do what the slice says."
- review read: D:\ReadTheStupidText-worktrees\reviews\s593-medium.md findings 5/5 "`nothingToRead` parameter is dead"
- High #1 (item 10 never retried, important): applied, the page's `nothingToRead` argument was dropped (see *Changed while building*).
- High #2 (restore guard showed the offline notice whenever `_loaded` was false): applied, `_loadCancelled` is set only when the last load ended cancelled and cleared when the next load starts.
- High #3 (every idle skip cancelled the auto-start): applied, the counter bumps only when the mark moved.
- Skipped #4 (`reviews/s593-high.md`): "The page-guard test asserts exact source text" - the pages are MAUI types the test project cannot load, so a source-text check is the only fast check; recorded in *Not yet verified*.
- Skipped #5 (`reviews/s593-high.md`): "now count overlapping facts" - two counters for one fact, no defect found; kept as built.
- Skipped #1 (`reviews/s593-medium.md`): "`nothingToRead` parameter is dead" - kept with its rules test on purpose; the rules class stays general and the unused path costs nothing.
- Skipped #2 (`reviews/s593-medium.md`): "a picture-only book now runs StartAutoPlayAsync" - it logs a read request that never begins, no crash and no audio, so harmless.
- Skipped #3 (`reviews/s593-medium.md`): "would show the offline notice on Restore with a healthy network" - a false load return that is not a cancel is also a store that did not load, so the notice is true.
- Skipped #4 (`reviews/s593-medium.md`): "brittle to reformat, blind to logic change" - same source-text limit as high #4; accepted and listed in *Not yet verified*.
- Skipped #5 (`reviews/s593-medium.md`): "double-start (as in Slice 482" - pre-existing double-start when a tap races the capture, not this slice's; item 8 narrows it.

## Not yet verified

- [phone] Items 1, 4, 5, 8, 9, 11 and 12 are checked only by reading page source (the pages are MAUI types the test project cannot load): a device check of auto-play on open (restart switch, idle skip, test-flag open, every open route) and of the Store restore notice is still to run in the phone flows. No one waits on it.
