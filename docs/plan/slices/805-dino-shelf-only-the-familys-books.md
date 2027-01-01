### Slice 805 — Dino: the shelf holds only the books the family got, every other book lives in the Store
**Product:** Dino

*In progress (claimed 2027-01-01, side request), draft PR. Priority 9 (owner). Merges after Slice 801 part B (PR #2962).*

**Untried:** none

**Analytics:** `preview_started` keeps its detail, and from this version on only `book_page` is sent: previews start in the Store alone; the `shelf` detail, the lock origin `preview_end` and `book_page_opened` with the detail `preview_end` stay accepted for older apps and are marked so in `docs/analytics/events.md`. No new event: nothing new is shown.

**Touches:** `src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.ShelfFirstPart.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml` (under 20 lines), `src/Dino/DinoReader.App/StoryTile.cs` (over 20 lines), `src/Dino/DinoReader.App/StoreClient.ShelfIndex.cs` (over 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.ThankYou.cs` (under 20 lines), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.Core/ShelfBooks.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfListIndex.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfFirstPart.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfBooksTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/LockedScreenTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfListIndexTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfIndexSourceTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfFirstPartTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ThankYouTests.cs` (under 20 lines), `.maestro/dino/shelf-new-books.yaml` (over 20 lines), `tools/phone/checks/paid-shelf-locked.ps1` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `.maestro/dino/ios-shelf-new-books.yaml` (new, over 20 lines), `tools/phone/check-flow-ids.mjs` (under 20 lines), `tests/Dino/DinoReader.Tests/PushedPageBackArrowSourceGuardTests.cs` (under 20 lines)

**Owner's words (2027-01-01, Google Pixel):** "why the fuck the preview files of the new books are showing up in my fucking shelf?!", "Shelf is where the fucking books that parents selected live in! the fucking store is the place where the fucking books that they did not get/buy live in!" and "this is priority 9".

#### Cause (read in the code)

Slice 775 part C, released in `dino-v1.152.0`, puts every book of the store on the child's shelf after the family's own (`ShelfBooks.Build` in Core, `GalleryPage.ShelfPreview.cs`). The 2026-12-30 request said "Books not owned show a "New" badge and a small lock mark" on the shelf and its mock drew four; "every book of the store" was the planning session's own decision.

#### Decisions

- **The rule (owner, quoted above; Decision 183):** the shelf shows only books the family got or bought. A book they did not get or buy is only in the Store. This replaces the shelf lines of Slice 775 (section B of the 2026-12-30 request, board `Main`, and its first two own decisions).
- Decided by the planning session, following from the rule:
  - It holds on the child's shelf and the parents' shelf, online and offline, with and without Dino Plus. A Plus member's shelf shows the books they added; the other Plus books wait in the Store.
  - A book on the phone that is locked (Plus ended, or never bought) goes back to the behaviour before Slice 775: hidden on the child's shelf, greyed on the parents' shelf, its files kept (Slices 384 and 666).
  - Previews open only from a book page in the Store.
- **Stays as built:** the book just bought comes first on the shelf ("Back to the shelf"), a book being downloaded shows as its dark cover, the book page, the preview itself, the lock.

#### Work

- [x] **1.** The child's shelf lists only the family's own books: no store book, no "New" badge, no lock mark, no tap that previews or downloads from the shelf. Locked copies are hidden there again. The just-bought book is still first. Tests: a store list of 23 books and a family with 2 gives 2 tiles; the same with Plus running; a locked copy gives none; a bought book is first; a book on its way keeps its dark cover.
- [x] **2.** What only served the store books on the shelf is removed, each after checking it has no other caller: the preview and "For grown-ups" path from the shelf, the store cover fetches, the shelf index file (`store-shelf.json`, deleted from phones that have it), and the cut of the first screenful if no family shelf needs it. The full store list still loads only after the first layout. Tests that guarded the removed parts go with them; a test fails if the shelf ever reads the store list to add tiles.
- [x] **3.** The flow `shelf-new-books.yaml` becomes a check of the rule: the store has books the family does not own, the shelf shows none of them, the Store shows them and their preview opens from the book page. An iPhone twin is written, which closes the line "The iPhone twin of `shelf-new-books.yaml` is not written" in `plan.md`. `paid-shelf-locked.ps1` and every other flow that taps a store book on the shelf follow.
- [x] **4.** Docs: `docs/analytics/events.md` as in the Analytics line; the shelf rule in `src/Dino/DinoReader.App/CLAUDE.md`, so no later slice puts store books on the shelf again.

#### Verification

- `node .github/scripts/test-map.mjs run` green.
- Android (S21 or emulator), an iPhone simulator and the Windows VM: a start with owned and unowned books, the shelf shows only the owned ones, also after an app restart and offline; the preview opens from the Store.
- An update over an install of 1.152.x: the extra covers are gone at the first start and the family's books and their order are unchanged.
- The start with 23 store books is not slower than before (the first-layout and shelf-drawn marks of Slice 775 C1b).

**Built (cloud batch 1, 2027-01-01):** Core `ShelfBooks.Own` replaces `Build`/`ShelfCover`/`ShelfTap`/`ShelfEver`; `ShelfListIndex` and `ShelfFirstPart` (Core) and `GalleryPage.ShelfFirstPart.cs` are deleted; `GalleryPage.ShelfPreview.cs` keeps only `ChildShelfBooks`; `StoryTile` lost `Cover`, "New" and the lock mark (XAML badges gone); `StoreClient.ShelfIndex.cs` keeps only the list moment and deletes `store-shelf.json` once at the first start (`DeleteLegacyShelfIndex`); `CoverFilesOnDisk`/`CoverOnDisk` removed; `shelf-new-books.yaml` rewritten and `ios-shelf-new-books.yaml` written (closes the plan.md line "The iPhone twin of `shelf-new-books.yaml` is not written": the index pass removes it); `paid-shelf-locked.ps1` needed no change (it reads the parents' shelf banners). Rules added to `src/Dino/DinoReader.App/CLAUDE.md` and `docs/analytics/events.md`. Not built here: all of `src/Dino/DinoReader.App` (MAUI) and the Windows head; the flows were not run.

**Overlap:** Slice 801's app part (PR #2962) also changes `GalleryPage.ShelfPreview.cs`, `GalleryPage.xaml.cs`, `StoreClient.cs` and `StoryTile.cs`; whichever merges second brings in `main` first.
