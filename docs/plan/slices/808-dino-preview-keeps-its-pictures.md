### Slice 808 — Dino: a free preview always has its pictures
**Product:** Dino

*Built 2027-01-01, merged as PR #2996 (494306d01); proven live the same day. A bug found while checking the newly shipped book The Fisherman and His Wife in the app; the owner approved that book the same day.*

**Untried:** none

**Analytics:** none: a publishing repair; no screen, button or choice changes.

**Touches:** `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/PreviewPack.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/PreviewPack*.cs` (over 20 lines)

#### Evidence (2027-01-01)

- In the app (Android emulator, Debug build of d5cb73928) the Fisherman's free preview shows an empty cream area where the picture belongs, on both pages, upright and sideways, in English and Farsi. Sound and words are right. Screenshots: `D:\ReadTheStupidText-worktrees\reviews\books-2027-01-01\pass2\`.
- The live file `preview?v=1` of book `0642a1608ff048a48cdba0e38ebe14ec` is 7,788 bytes. Its `page-1.jpg`, `page-2.jpg` and cover are 131-byte Git LFS pointer texts, not pictures. Every other live preview is 457,002 bytes or more (all 31 books read).
- The full book is right: 25 pages, cover and back cover are real pictures.

#### Cause (read in the code and the run log)

Run 53173501977 is the first run that built a whole preview package inside the book's own step (Slice 804 A):

1. 17:49:51 the book's own pull; the package is built with real pictures.
2. 17:57:12 `clipPuller` in `publish-store-books.mjs` pulls with only the preview's clips as `--include`. `content.mjs pull` turns every file outside its include list back into a pointer stub ("3292 text or stub files written"), the pictures too.
3. 17:57:14 `build-preview --package` packs those stubs as pictures. Nothing refuses a stub picture: `PreviewPack` checks the manifest and the clips only.

So every new book, and every new story version, gets an empty preview from now on.

#### Work

- [x] **1. The preview is built from real pictures.** The pull before `build-preview` keeps every file the package needs (the cut's page pictures, the cover, and anything else `WritePackageAsync` reads) as well as the clips. `preview-needs` names them, or the pull is done another way that cannot turn them into stubs; the build's own list of needed files decides, not a second hand-kept list. Later steps of the same book, and of the next book, still find what they need.
- [x] **2. The builder refuses a stub.** `build-preview --package` fails with a clear line naming the file when a picture it packs is a Git LFS pointer or not a picture, so the book is not published with an empty preview.
- [x] **3. A broken preview already in the bucket is replaced, with no hand step.** `ensurePreview` skips a file that exists, so the Fisherman would keep its empty preview for good. The publisher recognises a preview package that is too small to hold pictures (or holds stubs) and builds it again under the same name, also for a live book that is otherwise up to date. Normal previews are never rebuilt. A phone that has not opened the broken preview gets the new file at its next open. A phone that has opened it keeps the empty copy (the app compares book and story version only, `FreePreview.cs` `HoldsStoryOf`) until it opens another book's preview (only one is kept), its cache is cleared, or the book gets a new version.
- [x] **4. Tests:** a pull plan that would stub a needed picture fails; a stub picture is refused; a broken package is rebuilt and a good one is left alone.
- [x] **5. Live proof:** after the merge the store run replaces the Fisherman's preview; read the live file (pictures, not pointers) and open it in the app. Done 2027-01-01: store run 53187874278 replaced it (7,788 to 605,872 bytes; both page pictures and the cover are real pictures); on the Android emulator with fresh app data the pictures show on pages 1 and 2 upright and page 1 sideways (`p3-fisher` PASS, 131.5 s), and the Wolf plays in Farsi (`p3-wolf` PASS, 90.3 s).

#### Review (2027-01-01, high, `reviews/s808-high.md`): 1 important, 3 small

*From review:*

- Skipped #1 (`reviews/s808-high.md`): "important (correctness) src/Dino/DinoReader.Core/FreePreview.cs:110 A phone that already opened the empty" not applied because it is accepted with no code change, which the finding names as a way out. At most one real phone can hold the empty copy: the store's request log since 17:57Z (Ninjalog `api_requests`, route `preview`) has one preview opened by a released Android app (GB, book not recorded) and two from the US, which fit the only two US preview events of that time, both for other books. The copy goes as soon as another preview is opened; a new book version would make everyone download the whole book again. The sentence in the Work section is corrected, and the fix itself stops new cases.
- Small, not fixed: no test runs `PictureNeeds` itself; the list and the build differ for Good Enough, harmless today; two comments still say "only clips".

#### Found in the same check, not part of this slice

- Sideways, the top bar and the language switch cover the first line of words in the free preview (still so after 8 seconds): [Slice 810](810-dino-sideways-preview-bar-covers-words.md).
- On a tall phone the upright preview cuts the sides of the picture (the Wolf's page 1 loses half the Boy): the open point in [Slice 810](810-dino-sideways-preview-bar-covers-words.md).

#### Not yet verified

- None.
