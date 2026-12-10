# Slice 593 — Dino: follow-ups left in built slices 461 and 482
**Product:** Dino

*Planned 2026-12-09 by the feedback loop.*

The "not fixed" follow-ups of Slice 461 (`docs/plan/slices/461-dino-after-onboarding-next-book-and-store.md`, *Follow-ups*) and of Slice 482 (`docs/plan/slices/482-dino-book-auto-plays-on-open.md`, *Follow-ups*), one item each. Both slices are built and merged; these are what their reviews left.

**Touches:** `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/StoryActions.cs`, `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/ReadingSession.cs`, `src/Dino/DinoReader.Core/AutoPlayRules.cs`, `tests/Dino/DinoReader.Tests/StoreFreeFirstTests.cs`, `tests/Dino/DinoReader.Tests/AutoPlayRulesTests.cs`

From Slice 461:

1. [ ] A cancelled price wait leaves `_loaded` false, but a queued restore request still runs against empty rows and shows "Nothing found". Verify: a test cancels the wait with a restore queued and sees no "Nothing found" message. *Built: `RestoreNowAsync` shows the offline notice when the store is not loaded; source test added, not run (no dotnet here).*
2. [ ] `RefreshPricesAsync` disposes its cancellation sources while the lookup task can still fault unobserved after Cancel (Android ignores its token): keep them alive until the work ends and observe `work.Exception`. Verify: a test with a faulting lookup after Cancel leaves no unobserved exception. *`RefreshPricesAsync` no longer exists: the lookup is `SharedLookup` (not on Touches), which already observes a fault through `onFault`. Left unticked: any change there needs `src/Dino/DinoReader.App/SharedLookup.cs` and its test.*
3. [ ] `NothingFoundMessage` joins with `CurrentUICulture`, not `AppResources.Culture`: pass `AppResources.Culture.TwoLetterISOLanguageName`. Verify: a test with the two cultures different gets the app-culture text. *Already `AppResources.Culture.TwoLetterISOLanguageName` in `StorePage.xaml.cs`; source test added, not run.*
4. [ ] The highlight ends after `ReadFromShelfAsync` even if nothing opened (a lapsed book), and is not cleared when a book opens by another route (`StoryActions.cs`). Verify: a test opens a book by another route and the highlight is cleared; a lapsed book keeps it. *Already built: `StoryActions.ReadAsync` clears the highlight after any open, a lapsed book returns first, the gallery listens to `Ended`; source test added, not run.*
5. [ ] The banner is armed before `ReplaceRoot`; confirm that a reused Gallery re-runs `ApplyShelfBanners`. Verify: a device or unit check shows the banner on a reused Gallery. *Needs a device or a Gallery unit check; not done.*
6. [ ] Two tests in `StoreFreeFirstTests.cs` assert source text with literal CRLF/tab layout: make them layout-proof. Verify: both pass with LF line endings and spaces. *Built: both source tests fold all whitespace; not run.*
7. [ ] Item 2's `ui` event ("highlight shown", `worker/events.ts`, `UiUsage.cs`), only if counting by `shelf:play` plus `intro_ended` is not enough. Verify: decide from the live counts; written down in this item either way. *Decision: counting by `shelf:play` plus `intro_ended` is enough, no new `ui` event (no live counts were readable from this session; nothing in `worker/` or `UiUsage.cs` changed).*

From Slice 482:

8. [ ] `SwitchLanguageAsync` starts through `_session.StartAtAsync` without bumping `_readRequests`, so an auto-start could in theory run over a restart switch while idle. Verify: a test shows no auto-start over a restart switch. *Built: `ReadingSession.StartRequests`, compared by the auto-start; source test added, not run.*
9. [ ] `ReadingPage.SuppressAutoPlayForTests` is a process-wide DEBUG static that works only because `Load` runs synchronously inside `ReadingForAsync`: make it per page. Verify: an overlapping real open is not suppressed by a test flag. *Built: the flag is read once per page (`_suppressAutoPlay`). `Testing/DinoTestCommands.cs` (not on Touches) still sets the static default, so the page made after it keeps the old timing; not run.*
10. [ ] An empty-sentence first look spends the claim (`started` is true when `_sentences.Count == 0`, `ReadingPage.xaml.cs:238`), so a picture-only or late-split book never auto-plays. Verify: a test with an empty first look and a later split still auto-plays once. *Built: `TryClaim(..., nothingToRead)` does not spend the claim; rules test added, not run.*
11. [ ] A Skip while idle moves the mark and is not counted by the `_readRequests` guard (`ReadingPage.xaml.cs:294`), so the auto-start reads from the skipped-to sentence. Verify: a test skips while idle and the auto-start does not read from the skipped-to sentence. *Built: a skip while idle bumps `_readRequests`, so a waiting auto-start does not run; source test added, not run.*
12. [ ] Every `StoryActions.ReadAsync` open auto-plays (resume, link, keyboard), not only shelf taps, while Decision 1 of Slice 482 says "any book". Verify: settle against Decision 1 and record it; a test covers the chosen behaviour. *Decision: every origin auto-plays (Decision 1 of Slice 482, "any book"); `AutoPlayRules` takes no origin, covered by a source test, not run.*

**Done when** each item is ticked with a test.

## Not yet verified

- No `dotnet` in the cloud session: none of the new or changed tests were built or run. Items 1-12 stay unticked until `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` passes.
- Item 5 needs a device or Gallery check; item 2 needs `SharedLookup.cs`.
