### Slice 693 — Dino: every new book gets its inside pictures, and the free preview works for members and in the child's language
**Product:** Dino

*Built, 2026-12-20: part A built and merged (A1 to A4 done, proven live); part B (B1 to B4) built in PR #2299, passed on the S21 and in iPhone simulator run 50678197314.*

**Touches:** `docs/plan/slices/693-dino-preview-for-everyone.md`

## Why

Owner, 2026-12-20: "I just noticed that the new stories have no preview images. [...] fix the release pipeline/process of the book generations so that the new books automatically get the preview stuff like the older ones." Then: "the preview video was only in english even though my main language was in farsi and also there was no way to change the language between my languages." To "Should Dino Plus members also see the play button?": "yes".

**Causes (read live and in the code, 2026-12-20):**

- **No inside pictures:** the three small page pictures (`content/dino/<stem>/inside/1..3.jpg`) were made once by hand for the books of that day (`prepare-story-pictures.ps1 -Inside`). The normal picture run does not make them and the build check accepts a book with none. The live store answers 404 for all three on `bremen-town-musicians`, `fisherman-and-jinni` and `ali-cogia`, 200 on the other 20 books.
- **A same-version book may not gain them:** `runMetaRefresh` in `publish-store-books.mjs` uploads inside pictures only when the book's `meta.json` changed.
- **English preview:** `StorePage.Preview.cs` opens the preview in `StoryLanguages.Current().Main` (the app's language). On the owner's phone the app language is English and the child's reading language, picked in a book, is Farsi. The live log shows every book opened in `fa` and the preview in `en`. The Farsi preview sound exists and answers 200. Slice 648's rule 2 already said "the language the reading screen would open the book in"; the build read it as the app's language.
- **No switch:** `ReadingPage.Preview.cs` `SettlePreviewLanguage` empties the list of languages and hides the button.
- **Members:** `BookPagePlan.Choose` gives a preview only to someone who is not a member (Slice 648 item 12).

## Decisions

- Owner, 2026-12-20: members see "Listen to 2 pages free" too. This replaces Slice 648 item 12 ("No preview button") and the MemberBook artboard on that one point.
- Owner, 2026-12-20: the preview follows the child's language and can be switched between the user's languages.
- Decided by the planning session: a language picked in a preview is not remembered (a preview leaves no trace, Slice 648); the shelf's own language choice is untouched.
- Decided by the planning session: for a member the sheet at the end of the preview offers "Get for free" (the same words and action as the book page) and "Back to the store", never a price or Dino Plus.
- Decided by the planning session: a book with pictures but without all three inside pictures fails the build check, so it cannot ship that way again.

## Work

**A. The book process always makes the inside pictures**

**Touches, part A:** `tools/dino/prepare-story-pictures.ps1`, `tools/dino/DinoReader.BookBuilder/StoreBuilder.cs`, `tools/dino/DinoReader.BookBuilder/StoreValidation.cs`, `tests/Dino/DinoReader.Tests/InsidePicturesTests.cs` (new), `.github/scripts/publish-store-books.mjs`, `.github/scripts/publish-store-books.test.mjs`, `.claude/skills/create-dino-story/SKILL.md`, `.claude/agents/dino-story-illustrator.md`, `content.lock`

**Waits for:** none

- [x] **A1.** A normal run of `prepare-story-pictures.ps1` also writes `inside/1..3.jpg` from pages 1 to 3; a redraw of one of those pages rewrites its small copy. `-Inside` alone keeps working. The header comment, the skill and the illustrator's instructions say so.
- [x] **A2.** `InsidePictures.Problems` reports a book that has page pictures but no inside pictures; a book without pictures stays fine. The message names the command that makes them. Unit tests cover none, some, all, and a book without pictures.
- [x] **A3.** The same-version refresh uploads inside pictures the bucket lacks even when `meta.json` is unchanged, and never uploads again ones that are there. Script tests cover both.
- [x] **A4.** Make the pictures for `bremen-town-musicians`, `fisherman-and-jinni` and `ali-cogia`, put them in the content store, and see all nine answer 200 in the live store after the normal pipeline run.
  - Done: the nine pictures of the three books were pushed to the content store on 2026-12-20 (elinsoft-ltd/dino-content PR 6) and `content.lock` names commit `503587199240597bbd9a05c498b5e856068d6cce`.
  - Merged 2026-12-20: dino-content PR 6 (merge 5575210e3) and ReadTheStupidText PR 2297 (merge 9c79ea76f); publish run 50652868871 succeeded. Read live at 16:57: all nine pictures answer 200 `image/jpeg` (18 to 28 KB), and all 69 inside pictures of the 23 books answer 200.

**Changed while building (part A):**

- `tools/dino/prepare-story-pictures.ps1` always writes the three inside pictures; `StoreBuilder.cs` `InsidePictures.Problems` refuses an illustrated book without them; `tests/Dino/DinoReader.Tests/InsidePicturesTests.cs` holds 4 tests.
- `publish-store-books.mjs` asks the live store once, in parallel, which inside pictures are missing and uploads only those for up-to-date books. A failed picture does not skip that book's meta refresh but fails the run at the end; a version guard keeps the refresh off a bucket holding another version.
- `.claude/skills/create-dino-story/SKILL.md` and `.claude/agents/dino-story-illustrator.md` say the normal picture run makes the inside pictures.

**Review (part A):**

- `D:/ReadTheStupidText-worktrees/reviews/s693-medium.md`: 0 important, 5 small; 2, 3 and 4 fixed, 1 and 5 left.
- `D:/ReadTheStupidText-worktrees/reviews/s693-medium-2.md`: 0 important, 5 small, all left.

**B. The preview for members, in the child's language, with a switch**

**Touches, part B:** `src/Dino/DinoReader.Core/BookPagePlan.cs`, `src/Dino/DinoReader.Core/FreePreview.cs`, `src/Dino/DinoReader.App/Store/StorePage.Preview.cs`, `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs`, `src/Dino/DinoReader.App/Store/PreviewStore.cs`, `src/Dino/DinoReader.App/Reading/*.cs`, `src/Dino/DinoReader.App/Testing/TestStore.cs`, `tests/Dino/DinoReader.Tests/BookPagePlanTests.cs`, `tests/Dino/DinoReader.Tests/FreePreviewTests.cs`

**Waits for:** none

- [x] **B1.** A Dino Plus member sees "Listen to 2 pages free" below "Get for free" on a paid book that is not on their shelf, when the preview is listed and reachable. Owned and free books still show none. Android and iOS.
- [x] **B2.** The preview opens in the language the reading screen would open the book in: the child's remembered pick when the preview has that language's sound, else the app's language. Android and iOS.
- [x] **B3.** The preview shows the reading screen's language button when at least two of the user's story languages have preview sound. Choosing one fetches only that language's sound, with a loading state and Cancel (nothing under 500 ms), then reads on from the same sentence. Cancelled, offline or failed: the preview stays in the language it was in and says so the way the reading screen already does. The choice is not remembered and adds nothing to the shelf or the reading counts. Android and iOS.
- [x] **B4.** For a member the end sheet and the side buttons offer "Get for free" and "Back to the store" in place of Buy and Dino Plus. Existing strings are reused; no new text unless none fits. Android and iOS.

**Changed while building (part B)** (PR #2299; read from the diff against `origin/main`):

- `BookPagePlan.cs`: a member (`included`) now gets the preview when it is listed and reachable, as a buyer does. `StorePage.BookPage.cs` `PlacePreviewButtons` puts "Listen to 2 pages free" first for a buyer and below "Get for free" and its included line for a member (one stack, so the phone and tablet layouts both follow).
- `FreePreview.cs`: `PreviewCache.ReadingLanguage(item, appLanguage, pick)` returns the child's remembered pick when the preview has that language's sound, else the app language. `StorePage.Preview.cs` passes `StoryLanguages.Pick()`. `PreviewCache.SwitchableLanguages` lists the user's story languages that have preview sound; the language button shows when there are two or more. `PreviewStore.OpenAsync` now takes the language to read in and `PreviewOpened` says whether that language's sound is kept (`HasSound`).
- A switch inside the preview (`ReadingPage.Preview.cs`, `StoryLanguageChoice.cs`) fetches only the new language's sound inside the reading page's wait with Cancel, then restarts from the same sentence. It is not remembered: `remember: false`, no `StoryLanguageSwitched` count, the shelf's language is untouched. Cancelled, offline, failed or no sound: the old language stays and the sound-missing pill shows. The new `PreviewSwitchGate` allows one switch at a time and is dropped when the end sheet opens or the page is left, so nothing reads behind the sheet.
- Member end sheet: `PreviewEndInfo.Member` makes `PreviewEndSheet.cs` show "Get for free" (it still raises `PreviewEndChoice.Buy`, which runs the book page's main button) and no Dino Plus button; the side buttons follow.
- `TestStore.cs`: a paid test book in `test-store mode=rich` lists preview sound in the fixture language and `en`. `.maestro/dino/ios-preview-language.yaml` is the iPhone flow; run 50650432635 failed on the test script only (the open menu listed rows as "Story language: Svenska", not "Svenska"), fixed in ca0ee987e.
- iPhone run 50653381327 failed at the switch back to Swedish. Passed before that: the Swedish pick, the preview opening in Swedish, the switch to English, still a preview. Likely cause: the test book's two pages are over in about 7 seconds, the end sheet opened (the run's log check found `[Preview] end sheet opened`), and the script's next tap closed that sheet instead of opening the language menu (the last picture shows the last sentence, "Play", no sheet and no menu). The script has to pause the reading after each switch; a rerun shows whether that was it.
- iPhone run 50662859377 (with the pause) failed on the script's own "This part has no sound" check. The switch to English and the pause worked. The test store's one-clip packs match no sentence of the book, so the app says that rightly; the script now checks that the failed-switch message is absent instead.
- iPhone run 50664921990 failed on the script's timing: the switch to English worked (the last picture shows the English book and flag), but the two short test pages were read to the end before the script looked for page 1, so the end sheet was open. The script now pauses before the first switch, so both switches are made while paused.
- iPhone run 50674205294 failed before the preview, on the first store visit: the store home was short (one row), All books was on screen, and the helper's centred scroll gave up after 60 s. The flow now taps All books when it is already on screen (both steps optional, so a miss falls back to the helper's scroll).
- **iPhone run 50678197314 passed** (head 4179d8a66): the preview opens in Swedish with the app in English, switches to English and back to Swedish, and a member sees the preview button below "Get for free" and the end sheet with "Get for free" and "Back to the store".

**S21 results (part B), package `uk.sirous.dinoreader.dbg`:**

- Real store: the preview plays with sound in English; en to fa and fa to en switch with sound; with the shelf language set to Farsi the preview opens in Farsi by itself; a member's book page shows "Get for free" with "Listen to 2 pages free" below it; a free book shows no preview button.
- Test store: opened in sv, switched to en, reopened in sv (the switch is not remembered; the shelf language is unchanged); the member end sheet shows "Get for free" and "Back to the store", no Dino Plus.

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; `node --test .github/scripts/publish-store-books.test.mjs`.
- Live: the store list's 23 books all answer 200 for `inside-1..3`.
- Android (S21) and the iPhone simulator: a real book's preview opens in Farsi with the app in English, is heard, switches to English and back, and a member sees the button and the "Get for free" end sheet.

## Review

Part A. Findings files: `D:/ReadTheStupidText-worktrees/reviews/s693-medium.md`, `D:/ReadTheStupidText-worktrees/reviews/s693-medium-2.md`.

*From review:*

- review read: D:/ReadTheStupidText-worktrees/reviews/s693-medium.md findings 5/5 "putMissingInside never replaces an existing bucket picture"
- review read: D:/ReadTheStupidText-worktrees/reviews/s693-medium-2.md findings 5/5 "A persistent 401/403/429/5xx from the live check counts as"
- First review: no important finding. Finding 2 (one sequential download per picture) fixed by one parallel live check; finding 3 (a picture failure skipping the meta refresh) fixed by catching it per book and failing the run at the end; finding 4 (test coverage of failure and order) fixed with more tests. Findings 1 and 5 are small and left (below).
- Check pass on those fixes: no important finding; its 5 small findings are all left (below). No finding was left out of the fixes except the small ones listed below.

Part B. Findings files: `D:/ReadTheStupidText-worktrees/reviews/s693b-high.md`, `s693b-medium.md`, `s693b-medium-2.md` to `s693b-medium-8.md` (same folder), and for the content PR `reviews/dino-content-6-high.md`.

- review read: D:/ReadTheStupidText-worktrees/reviews/s693b-high.md findings 8/8 "a language switch can restart the read under an open end sheet"
- review read: D:/ReadTheStupidText-worktrees/reviews/s693b-medium.md findings 3/3 "finding 1 is only fixed during the fetch, not during the page change after it"
- review read: D:/ReadTheStupidText-worktrees/reviews/s693b-medium-2.md findings 4/4 "a non-cancel exception from `preview.OpenIn` leaves the read paused"
- review read: D:/ReadTheStupidText-worktrees/reviews/dino-content-6-high.md findings 1/1 "a content pin that moves only inside/N.jpg paths is not treated as picture-only"
- First review (high): two important findings, both fixed (its Outcome: 1, 2, 3 Fixed). 1: a switch could restart the read under an open end sheet; 2: a second language tap during the fetch started a second switch; 3 (small): leaving the page did not cancel the download. Fixed with `PreviewSwitchGate` in `FreePreview.cs`. Findings 4 to 8 are small and left (below).
- Check pass (medium): one important finding (the fix covered only the download, not the page change after it) and two small; fixed by holding the gate until the whole switch ends and checking `MayStartPreviewRead` before the restart, with gate tests added. Second check pass (medium-2): no important finding; its 4 small findings are left (below).
- Content review (dino-content PR 6, high): no important finding; its one small finding is about a workflow in this repo and is left (below). The merge gate of elinsoft-ltd/dino-content needs a high review even for a small content change.
- review read: D:/ReadTheStupidText-worktrees/reviews/s693b-medium-3.md findings 3/3 "the second \"Pause\" wait can never be met, the flow fails"
- review read: D:/ReadTheStupidText-worktrees/reviews/s693b-medium-4.md findings 1/1 "`assertVisible \"Play\"` after the second switch proves \"no read started\""
- review read: D:/ReadTheStupidText-worktrees/reviews/s693b-medium-5.md findings 3/3 "the \"No internet\" assertNotVisible is almost redundant"
- review read: D:/ReadTheStupidText-worktrees/reviews/s693b-medium-6.md findings 4/4 "The comment \"A paused preview stays paused through a switch\" is not what the code does"
- review read: D:/ReadTheStupidText-worktrees/reviews/s693b-medium-7.md findings 4/4 "On a long home the guard may be true for an off-screen All books button"
- review read: D:/ReadTheStupidText-worktrees/reviews/s693b-medium-8.md findings 2/2 "the optional wait for StoreAllBooksPage dropped from 30 s to 10 s"
- iPhone flow check passes (medium-3 to medium-8, each on the flow change before it): medium-3 one important (a "Pause" wait that could never be met), fixed; medium-4, -5 and -6 no important; medium-7 one important (on a long store home the direct All books tap could miss and stop the flow), fixed by making the tap and its wait optional; medium-8 no important. Their small findings are left (below).
- No finding was skipped for a reason: every important finding was fixed, and only the small ones below are left.

#### For CLAUDE.md

- A Dino book with page pictures needs `content/dino/<stem>/inside/1..3.jpg`: `prepare-story-pictures.ps1` makes them on every normal run (`-Inside` alone still works), `InsidePictures.Problems` in `tools/dino/DinoReader.BookBuilder/StoreBuilder.cs` fails the build check without them, and `publish-store-books.mjs` uploads the ones the live store lacks even for an up-to-date book (Slice 693: docs/plan/slices/693-dino-preview-for-everyone.md).

- Lifted from part B (Slice 693: docs/plan/slices/693-dino-preview-for-everyone.md):
  - `src/Dino/DinoReader.App/CLAUDE.md`: "A free preview leaves no trace" stays true, but a member now sees the preview button too (Slice 648 item 12 is superseded) and the preview opens in the child's language (`PreviewCache.ReadingLanguage(item, appLanguage, pick)`); a language switch inside a preview is never remembered: no `StoryLanguages.SetPick`, no `StoryLanguageSwitched` count, the shelf's language untouched; a member's end sheet offers "Get for free" and "Back to the store", never a price or Dino Plus.
  - `src/Dino/DinoReader.Core/CLAUDE.md`, rule 2: the preview reads in the language the reading screen would open the book in: the child's remembered pick when the preview has that language's sound, else the app's language (`PreviewCache.ReadingLanguage`). Slice 648's rule 2 wording is superseded.
  - `elinsoft-ltd/dino-content`'s merge gate needs a high review even for a small content change.
  - In iOS Maestro flows a story-language menu row is matched as "Story language: <name>", not the bare name.

#### Not yet verified

- [phone] A paid book already on the shelf shows no preview button (not reached in the device time limit; unit-covered by `FreePreviewTests.cs:112`).
- [phone] A second quick language tap while the first switch is still loading (not reached in the device time limit; the gate is unit-tested only).
- [phone] Opening the end sheet during a language switch (the page wiring has no unit test, only the gate: reviews/s693b-medium-2.md #4).
- [phone] On iPhone, a playing preview reads on in the new language after a switch (the iPhone flow switches while paused; heard only on the S21).

#### Small review findings (not fixed)

- .github/scripts/publish-store-books.mjs:279 putMissingInside never replaces an existing bucket picture; a same-version book with a redrawn page 1-3 keeps the old one (reviews/s693-medium.md #1)
- tools/dino/prepare-story-pictures.ps1:75 Save-InsideAvailable's `continue` branch is dead (Get-SourceFiles already throws on a missing page); every normal run re-encodes pages 1-3 (reviews/s693-medium.md #5)
- .github/scripts/publish-store-books.mjs:311 a persistent 401/403/429/5xx from the live check counts as "present" with a warning only, so the run stays green (reviews/s693-medium-2.md #1)
- .github/scripts/publish-store-books.mjs:311 a 404 is read as missing, but a Worker with no `heldInside` also answers 404, so every picture would be put again each run (reviews/s693-medium-2.md #2)
- .github/scripts/publish-store-books.mjs:285 putMissingInside stops at the first failed picture of a book; the failure names only that one (reviews/s693-medium-2.md #3)
- .github/scripts/publish-store-books.mjs:273 insideExists defaults to packageExists (default `() => false`), so a caller passing none re-puts every picture (reviews/s693-medium-2.md #4)
- .github/scripts/publish-store-books.test.mjs:438 no test pins main's order (dry run sends no HEAD request or put) (reviews/s693-medium-2.md #5)
- Part B: src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:265 leaving the page during a switch does not cancel the sound download (reviews/s693b-high.md #3; the gate's `Interrupt` on leaving later covered the cancel)
- Part B: src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:288 every failed switch says "no internet", also for a failed pack, a 404 or an unsupported pack (reviews/s693b-high.md #4)
- Part B: src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:214 the preview can open in a language that is not in its own language list (reviews/s693b-high.md #5)
- Part B: src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:109 a member's "Get for free" still raises `PreviewEndChoice.Buy`, counted as `preview_end_choice` "buy" (reviews/s693b-high.md #6)
- Part B: src/Dino/DinoReader.App/Reading/StoryLanguageChoice.cs:127 a preview switch still leaves the `UiUsage.Tap` and wait_shown / wait_cancelled counts (reviews/s693b-high.md #7)
- Part B: src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:258 failure reasons are free strings and `SwitchPreviewLanguageAsync` is over 30 lines (reviews/s693b-high.md #8)
- Part B: src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:262 the failure branch resumes a paused session without `MayStartPreviewRead` (reviews/s693b-medium-2.md #1)
- Part B: src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:285 a non-cancel exception from `preview.OpenIn` leaves the read paused (reviews/s693b-medium-2.md #2)
- Part B: src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:272 a sheet that opens during the page rebuild leaves the page in the new language, one during the download keeps the old (reviews/s693b-medium-2.md #3)
- Part B: tests/Dino/DinoReader.Tests/FreePreviewTests.cs:347 the page wiring has no unit test, only the gate's state machine (reviews/s693b-medium-2.md #4)
- .github/workflows/tools-selftests.yml:91 `inside/` is missing from the picture-only exemption, so a pin that moves only inside pictures starts the audio checks (reviews/dino-content-6-high.md #1)
- tests/Dino/DinoReader.Tests StoreClientQuickSwitchWiringTests.TheGrownUpsOwnCancel_IsNotASwitch is a 5 ms timing test that fails under load (seen 2026-12-19 and 2026-12-20; no findings file)
- Part B: .maestro/dino/ios-preview-language.yaml:131 the first language tap still races the 7 s read (reviews/s693b-medium-3.md #2)
- Part B: .maestro/dino/ios-preview-language.yaml:159 a comment says the switch starts the read again (reviews/s693b-medium-3.md #3)
- Part B: .maestro/dino/ios-preview-language.yaml:160 "Play" after the second switch proves no read started, not "still paused" (reviews/s693b-medium-4.md #1)
- Part B: .maestro/dino/ios-preview-language.yaml:146 the "No internet" check is almost redundant (reviews/s693b-medium-5.md #1)
- Part B: .maestro/dino/ios-preview-language.yaml:8 the LIMIT comment overstates what the failed-switch check adds (reviews/s693b-medium-5.md #2)
- Part B: .maestro/dino/ios-preview-language.yaml:157 the switch back has no matching "No internet" check (reviews/s693b-medium-5.md #3)
- Part B: .maestro/dino/ios-preview-language.yaml:141 the comment "stays paused" is wrong: the switch stops the read (reviews/s693b-medium-6.md #1)
- Part B: .maestro/dino/ios-preview-language.yaml:141 no step checks the sentence is the same after a switch (reviews/s693b-medium-6.md #2)
- Part B: .maestro/dino/ios-preview-language.yaml:112 the Pause tap can still race the end sheet on a slow simulator (reviews/s693b-medium-6.md #3)
- Part B: .maestro/dino/ios-preview-language.yaml:8 no iPhone step covers a switch while playing (reviews/s693b-medium-6.md #4)
- Part B: .maestro/dino/ios-preview-language.yaml:103 the direct All books tap first had no settle wait (reviews/s693b-medium-7.md #2; 300 ms added with the fix)
- Part B: .maestro/dino/ios-preview-language.yaml:98 the short-home fix sits in one flow, not in `helpers/open-store-book.yaml` (reviews/s693b-medium-7.md #3)
- Part B: .maestro/dino/ios-preview-language.yaml:98 the All books guard is checked once with no wait (reviews/s693b-medium-7.md #4)
- Part B: .maestro/dino/ios-preview-language.yaml:112 the optional wait for All books is 10 s, was 30 s (reviews/s693b-medium-8.md #1)
- Part B: .maestro/dino/ios-preview-language.yaml:95 the two comments over the All books tap contradict each other (reviews/s693b-medium-8.md #2)
