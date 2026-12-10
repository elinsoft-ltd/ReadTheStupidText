# Slice 593 — Dino: follow-ups left in built slices 461 and 482
**Product:** Dino

*Planned 2026-12-09 by the feedback loop.*

The "not fixed" follow-ups of Slice 461 (`docs/plan/slices/461-dino-after-onboarding-next-book-and-store.md`, *Follow-ups*) and of Slice 482 (`docs/plan/slices/482-dino-book-auto-plays-on-open.md`, *Follow-ups*), one item each. Both slices are built and merged; these are what their reviews left.

**Touches:** `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/StoryActions.cs`, `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/ReadingSession.cs`, `src/Dino/DinoReader.Core/AutoPlayRules.cs`, `tests/Dino/DinoReader.Tests/StoreFreeFirstTests.cs`, `tests/Dino/DinoReader.Tests/AutoPlayRulesTests.cs`

From Slice 461:

1. [ ] A cancelled price wait leaves `_loaded` false, but a queued restore request still runs against empty rows and shows "Nothing found". Verify: a test cancels the wait with a restore queued and sees no "Nothing found" message.
2. [ ] `RefreshPricesAsync` disposes its cancellation sources while the lookup task can still fault unobserved after Cancel (Android ignores its token): keep them alive until the work ends and observe `work.Exception`. Verify: a test with a faulting lookup after Cancel leaves no unobserved exception.
3. [ ] `NothingFoundMessage` joins with `CurrentUICulture`, not `AppResources.Culture`: pass `AppResources.Culture.TwoLetterISOLanguageName`. Verify: a test with the two cultures different gets the app-culture text.
4. [ ] The highlight ends after `ReadFromShelfAsync` even if nothing opened (a lapsed book), and is not cleared when a book opens by another route (`StoryActions.cs`). Verify: a test opens a book by another route and the highlight is cleared; a lapsed book keeps it.
5. [ ] The banner is armed before `ReplaceRoot`; confirm that a reused Gallery re-runs `ApplyShelfBanners`. Verify: a device or unit check shows the banner on a reused Gallery.
6. [ ] Two tests in `StoreFreeFirstTests.cs` assert source text with literal CRLF/tab layout: make them layout-proof. Verify: both pass with LF line endings and spaces.
7. [ ] Item 2's `ui` event ("highlight shown", `worker/events.ts`, `UiUsage.cs`), only if counting by `shelf:play` plus `intro_ended` is not enough. Verify: decide from the live counts; written down in this item either way.

From Slice 482:

8. [ ] `SwitchLanguageAsync` starts through `_session.StartAtAsync` without bumping `_readRequests`, so an auto-start could in theory run over a restart switch while idle. Verify: a test shows no auto-start over a restart switch.
9. [ ] `ReadingPage.SuppressAutoPlayForTests` is a process-wide DEBUG static that works only because `Load` runs synchronously inside `ReadingForAsync`: make it per page. Verify: an overlapping real open is not suppressed by a test flag.
10. [ ] An empty-sentence first look spends the claim (`started` is true when `_sentences.Count == 0`, `ReadingPage.xaml.cs:238`), so a picture-only or late-split book never auto-plays. Verify: a test with an empty first look and a later split still auto-plays once.
11. [ ] A Skip while idle moves the mark and is not counted by the `_readRequests` guard (`ReadingPage.xaml.cs:294`), so the auto-start reads from the skipped-to sentence. Verify: a test skips while idle and the auto-start does not read from the skipped-to sentence.
12. [ ] Every `StoryActions.ReadAsync` open auto-plays (resume, link, keyboard), not only shelf taps, while Decision 1 of Slice 482 says "any book". Verify: settle against Decision 1 and record it; a test covers the chosen behaviour.

**Done when** each item is ticked with a test.
