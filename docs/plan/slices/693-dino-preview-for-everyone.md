### Slice 693 — Dino: every new book gets its inside pictures, and the free preview works for members and in the child's language
**Product:** Dino

*In progress, 2026-12-20: part A built (A1 to A3 done, A4 waits for its live proof after the merge, no device check applies to part A); part B (B1 to B4) is in progress in a separate PR.*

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
- [ ] **A4.** Make the pictures for `bremen-town-musicians`, `fisherman-and-jinni` and `ali-cogia`, put them in the content store, and see all nine answer 200 in the live store after the normal pipeline run.
  - Done: the nine pictures of the three books were pushed to the content store on 2026-12-20 (elinsoft-ltd/dino-content PR 6) and `content.lock` names commit `503587199240597bbd9a05c498b5e856068d6cce`.
  - Remains: after the merge, the normal pipeline run uploads them and the nine addresses (`inside-1..3` of the three books) must answer 200 in the live store. Not ticked until read.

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

- [ ] **B1.** A Dino Plus member sees "Listen to 2 pages free" below "Get for free" on a paid book that is not on their shelf, when the preview is listed and reachable. Owned and free books still show none. Android and iOS.
- [ ] **B2.** The preview opens in the language the reading screen would open the book in: the child's remembered pick when the preview has that language's sound, else the app's language. Android and iOS.
- [ ] **B3.** The preview shows the reading screen's language button when at least two of the user's story languages have preview sound. Choosing one fetches only that language's sound, with a loading state and Cancel (nothing under 500 ms), then reads on from the same sentence. Cancelled, offline or failed: the preview stays in the language it was in and says so the way the reading screen already does. The choice is not remembered and adds nothing to the shelf or the reading counts. Android and iOS.
- [ ] **B4.** For a member the end sheet and the side buttons offer "Get for free" and "Back to the store" in place of Buy and Dino Plus. Existing strings are reused; no new text unless none fits. Android and iOS.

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

#### For CLAUDE.md

- A Dino book with page pictures needs `content/dino/<stem>/inside/1..3.jpg`: `prepare-story-pictures.ps1` makes them on every normal run (`-Inside` alone still works), `InsidePictures.Problems` in `tools/dino/DinoReader.BookBuilder/StoreBuilder.cs` fails the build check without them, and `publish-store-books.mjs` uploads the ones the live store lacks even for an up-to-date book (Slice 693: docs/plan/slices/693-dino-preview-for-everyone.md).

#### Not yet verified

- [chrome] A4: the nine `inside-1..3` addresses of `bremen-town-musicians`, `fisherman-and-jinni` and `ali-cogia` answer 200 in the live store after the first publish run that follows the merge.
- [chrome] The store list's 23 books all answer 200 for `inside-1..3`.

#### Small review findings (not fixed)

- .github/scripts/publish-store-books.mjs:279 putMissingInside never replaces an existing bucket picture; a same-version book with a redrawn page 1-3 keeps the old one (reviews/s693-medium.md #1)
- tools/dino/prepare-story-pictures.ps1:75 Save-InsideAvailable's `continue` branch is dead (Get-SourceFiles already throws on a missing page); every normal run re-encodes pages 1-3 (reviews/s693-medium.md #5)
- .github/scripts/publish-store-books.mjs:311 a persistent 401/403/429/5xx from the live check counts as "present" with a warning only, so the run stays green (reviews/s693-medium-2.md #1)
- .github/scripts/publish-store-books.mjs:311 a 404 is read as missing, but a Worker with no `heldInside` also answers 404, so every picture would be put again each run (reviews/s693-medium-2.md #2)
- .github/scripts/publish-store-books.mjs:285 putMissingInside stops at the first failed picture of a book; the failure names only that one (reviews/s693-medium-2.md #3)
- .github/scripts/publish-store-books.mjs:273 insideExists defaults to packageExists (default `() => false`), so a caller passing none re-puts every picture (reviews/s693-medium-2.md #4)
- .github/scripts/publish-store-books.test.mjs:438 no test pins main's order (dry run sends no HEAD request or put) (reviews/s693-medium-2.md #5)
