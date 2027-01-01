### Slice 804 — Dino: a free preview never loses its sound when a book gets new sound
**Product:** Dino

*In progress (2027-01-01): part A merged as PR #2981 (205e2d1c1), part C merged as PR #2980 (1258cff6c), part B is built (PR #2992). Approved work, free to start: the earlier hold ("starts only on build it") was the session's own, not the owner's; the owner asked why it was held (2027-01-01) and it is lifted.*

**Untried:** none

**Analytics:** `fallback` `premade_audio:preview_no_sound_unlisted` (the preview opened or switched to a language with no preview sound this app can read) and `premade_audio:preview_no_sound_failed` (listed, but not on the phone because its download failed), each with the book and language, once per preview open and language: how often a preview is silent, for which book, language and why.

**Touches:** `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `.github/workflows/dino-store.yml` (over 20 lines), `.github/scripts/check-hidden-packs.mjs` (over 20 lines), `.github/scripts/check-hidden-packs.test.mjs` (over 20 lines), `tools/dino/upload-store-story.ps1` (over 20 lines), `worker/stories.ts` (under 20 lines), `worker/stories-preview.test.mjs` (over 20 lines), `worker/events/lists.ts` (under 20 lines), `src/Shared/Sirous.Reading.Application/Usage/FallbackKind.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/SoundPackStatus.cs` (over 20 lines), `src/Dino/DinoReader.Core/FreePreview.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/FreePreviewTests.cs` (over 20 lines)

**Owner's words (2027-01-01, Google Pixel):** "I tried the fucking app again. it said it doesn't have any audio".

#### Evidence (2027-01-01)

- The app's requests (Ninjalog `api_requests`): one Android release phone at 12:22:43Z loaded the list, fetched 6 book sounds (all 200), opened a free preview at 12:22:56Z (200) and asked for no `preview_audio`. The owner's message came at 12:23:26Z. That it was the owner's phone is inferred from platform and time; the log names no book or phone model.
- Live list after the 11:35Z `dino-store.yml` run (ended 12:29Z): six paid books offer a preview with no `previewAudio` in any language (The Fox and the Crow, The Ant and the Grasshopper, Freddy and the Slipper, The Three Billy Goats Gruff, The Town Mouse and the Country Mouse, The Ugly Duckling). The Tortoise and the Hare (paid) offers no preview at all.
- dino-v1.152.5 then shows "This part has no sound" (`Reading/SoundPackStatus.cs`, `ShowPreviewNoSound`).

#### Cause (read in the code and run logs)

- The Worker offers a language's preview sound only at the listed pack version (`worker/stories.ts` `offeredPreviewAudio`; the tables' `book_sound_versions.has_preview`), and the preview itself only at the listed story version (`offersPreview`). So a new pack or a new story version takes the old preview offline the moment `meta.json` is listed.
- `dino-store.yml` builds previews only after every book is published (`--preview-behind`, `--previews`), at most `PREVIEW_BOOKS_PER_RUN` = 6 books a run, rotating by run number. Behind that limit a book stays silent until its turn; runs are one daily schedule plus content pushes and hand starts.
- The run that ended 12:29Z planned 6 books (133 files). Still missing after it: the six above and The Tortoise and the Hare.
- **The Tortoise and the Hare:** nothing in the logs read says its preview fails. Previews were built for its story v30 and v31; the live book is v32, and the Worker offers a preview only at the listed version. It is waiting in the same 6-a-run queue.
- The preview steps of that run took 5 minutes for 6 books (12:23:56Z to 12:28:58Z: fetch, build, upload).

#### Design (the planner's proposal, not the owner's words)

**The preview goes up before the book is listed as new.** For each paid book the publisher builds and uploads the preview package (at the settled story version) and the preview sound of every listed pack version **before** that book's `meta.json`. The files are named by version, so nothing changes on a phone until `meta.json` is listed; then the new pack and the new preview sound appear together.

- A paid book whose preview cannot be built completely is **not** published in that run: its live version, sound and preview stay, it is named and the job ends red. This replaces Slice 648's rule 2 ("never holds back the book itself"); other books are not held back.
- No limit of books for previews. Books left when the job's time runs out keep their old version and old preview, and the next run does them.
- Rejected: keep offering the previous preview sound. The Worker cannot tell whether old clips fit the new text, and the app puts the new pack's reader fields on whatever preview sound is listed (`StoreCatalog.PreviewAudioIn`).

#### Work

**A. The preview is published with its book**
*Built (2027-01-01), merged as PR #2981 (205e2d1c1).*
**Touches, part A:** `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `.github/workflows/dino-store.yml` (over 20 lines), `tools/dino/upload-store-story.ps1` (over 20 lines), `worker/stories.ts` (under 20 lines), `worker/stories-preview.test.mjs` (over 20 lines), `.github/scripts/ship-targets.test.mjs` (under 20 lines)
**Waits for:** none

- [x] **A1.** In the book-by-book loop, a paid book's preview files (package at the settled version, sound for every language `meta.json` lists) are built where the bucket lacks them and uploaded to the private bucket before `meta.json`; the clips they need are pulled with the book. The build gets no Cloudflare write token, as today. A file that cannot be built or sent leaves that book unpublished and named. Tests: upload order; a new pack version and a new story version each send their preview first; a failed preview sends no `meta.json` and the next book still goes.
- [x] **A2.** `PREVIEW_BOOKS_PER_RUN`, the rotation and the separate preview steps after the loop are removed; a book whose live preview is missing today gets it in the same per-book step, so one run clears the backlog. Test: 13 books behind are all planned.
- [x] **A3.** The hand upload `upload-store-story.ps1` follows the same order, or refuses a paid book whose preview files are not in the folder or the bucket. Test plus a `-CheckOnly` run on the PC.
- [x] **A4.** A phone still holding the list from before a publish gets the old preview it names: the two preview routes serve any version whose file is in the private bucket (paid books only; a missing file stays 404), not only the version the list offers now. Test in `stories-preview.test.mjs`.

*Built:*
- `dino-store.yml`'s separate preview steps and `PREVIEW_BOOKS_PER_RUN` are gone; `publish-store-books.mjs` builds and sends a paid book's missing preview files in the per-book step, before `meta.json`. Files the live list already offers are not probed in the bucket.
- `upload-store-story.ps1` follows the same order; `-CheckOnly` reports the preview files and sends nothing.
- The Worker's two preview routes serve any version whose file is in the private bucket (paid books only).

**B. The publish guard checks previews**
**Touches, part B:** `.github/scripts/check-hidden-packs.mjs` (over 20 lines), `.github/scripts/check-hidden-packs.test.mjs` (over 20 lines), `.github/workflows/dino-store.yml` (under 20 lines), `.github/scripts/publish-store-books.mjs` (under 20 lines)
**Waits for:** A (checks the files its per-book step sends)

- [x] **B1.** The Slice 801 part C guard also holds the preview rule: before a paid book's `meta.json` goes up, the preview package and a preview sound for every language it lists are in the bucket; otherwise it names the book and languages and that book is not sent. Test: one language missing fails; all present passes.
- [x] **B2.** After the run, the live list is read back: every paid book has `previewUrl`, and `previewAudio` for every app language it has in `audio`; anything missing is named and the job ends red. Test: a replay of the list of 2027-01-01 (six books without sound, Tortoise without a preview) names all seven. The reader rule is inherited: a preview sound carries its full pack's reader fields, which the guard already checks.

*Built, part B (cloud batch 1):* `previewGaps` / `assertPreviewInBucket` (`publish-store-books.mjs`) ask the bucket for every preview file (also those the live list names) right after `ensurePreview` and before `meta.json`; a gap names the book and languages and leaves the book unpublished. `check-hidden-packs.mjs --read-back [--live-file <json>]` (read-only, runnable by hand) reads the live list and names every paid book without `previewUrl` or without `previewAudio` for a language in `audio`; `dino-store.yml` runs it after the publish. Tests replay the 2027-01-01 list (seven books named). This also clears two part A small notes (listed files not probed; no test).

**C. A silent preview is counted**

*Built (2027-01-01, PR #2980); parts A and B are separate.*
**Touches, part C:** `worker/events/lists.ts` (under 20 lines), `src/Shared/Sirous.Reading.Application/Usage/FallbackKind.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/SoundPackStatus.cs` (over 20 lines), `src/Dino/DinoReader.Core/FreePreview.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/FreePreviewTests.cs` (over 20 lines), `worker/events.test.mjs` (under 20 lines), `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Preview.cs` (under 20 lines)
**Waits for:** none

- [x] **C1.** The two `fallback` reasons of the Analytics line, in the app and in the Worker's closed list, sent from the preview branch of `ShowAudioStatus` (today it "counts nothing"), on Android, iOS and Windows. Tests: each reason fires once with book and language; a preview with sound sends none; the Worker accepts both.

*Built, part C:*
- `PreviewSilenceLog` (`src/Dino/DinoReader.Core/FreePreview.cs`) picks the reason and counts each language once per open of a preview. `SoundPackStatus.cs` sends it from the preview branch through `UsageCounter.RecordFallback`. It is shared code, so Android, iOS and Windows work alike.
- Nothing is counted while a language switch is still fetching its sound, nor when the preview's sound is on the phone (`PreviewReading.HasSound`, set by both openers and by a saved switch): a single silent piece of an installed sound is not a silent preview.
- Checked: the `store-preview` flow passed on the Android emulator, with the English preview sound installed and no `preview_no_sound` line in the app log.

*From review:* level high found 1 important (a preview with its sound on the phone was counted as a failed download), fixed with tests; the check pass (medium) found 0 important.
- review read: reviews/804c-high.md findings 3/3 "A preview that has its sound is counted as `preview_no_sound_failed` as soon as one piece is silent."
- review read: reviews/804c-check.md findings 1/1 "`HasSound` means an installed version folder with a manifest file exists, not that its clips play"
- Applied #1 and #3 (`reviews/804c-high.md`, its Outcome section).
- Skipped #2 (`reviews/804c-high.md`): "a silent preview is counted under the book's own language" - small finding; only important findings go to the fixer.
- Skipped #1 (`reviews/804c-check.md`): "a preview with a damaged pack is silent and no longer counted" - small finding; only important findings go to the fixer.

#### Not yet verified

- [session] Part C: the two counts appear in `dino_usage` from a production build, in the first Dino release that carries this; until the Worker with the two new reasons is deployed they are not stored.
- [phone] Part C: a really silent preview sends its row on a device; only unit tests cover that, the emulator run had sound.
- [session] Part C: the iOS head was not built on this PC.

#### Small review findings (not fixed)

- Part C, `src/Dino/DinoReader.App/Reading/SoundPackStatus.cs`: if a book had no complete text table for the app language, a silent preview would be counted as `failed` under the book's own language, whose sound was never asked for. Books ship with every language translated, so no shipped case is known (reviews/804c-high.md, finding 2).
- Part C, `src/Dino/DinoReader.App/Store/PreviewStore.cs`: an installed preview sound that is damaged on the phone reads as having sound, so its silence is not counted; no shipped path to it is known (reviews/804c-check.md, finding 1).

#### Not yet verified (part A)

- **A3:** a real send with `upload-store-story.ps1` was not done. Checked 2027-01-01 on the PC: `-CheckOnly` for The Tortoise and the Hare (paid) found its package and 22 preview sounds in the bucket and exited 0; with a raised `fa` pack version it named the missing file and exited 1.
- **A1/A2:** the real `preview-needs` / `build-preview` / clip pull inside the book loop (`previewStepFor`) could not be run on the PC. `dino-store.yml` run 53173501977 (commit 686ae960e, holds part A, success) sent one `meta.json`, for fisherman-and-his-wife (story 0642a1608ff048a48cdba0e38ebe14ec), and its `preview-v1.dino` plus 22 preview sounds were uploaded before that `meta.json`. No other book was sent in that run, so the order for an already-live paid book with new sound is still unproven.

#### From review (part A)

- review read: reviews/s804a-medium.md findings 3/3 "is now false when preview files were already sent"
- First review, level high in the cloud (a comment on PR #2981, no findings file): 0 important, 7 small. Applied per the fixer report (the CLOUD TRIAGE comment on PR #2981): #1 (preview files the live list offers are not probed), #4 (only the book's own clip paths are pulled), #5 (the preview check runs before the public copy is deleted), #6 (the temp folder is removed after each book; an id with no content folder is a named error), and #2 in part (inside pictures are refreshed before the preview step).
- The rest of #2 stays: the `meta.json` refresh is held back by design (Design above: a paid book whose preview cannot be built completely is not published in that run; a refreshed `meta.json` could list a pack with no preview sound).
- #3 stays: the extra R2 `head` is needed, because the book list comes from the tables, which hold only the offered version; without it an older version is never found (A4).
- #7 (docs) is for the index pass: see For CLAUDE.md below.
- Check pass (medium) on the fixes: 0 important, 3 small, listed under Small review findings below.

#### Small review findings (not fixed) (part A)

- 3 lines, moved to docs/plan/small-findings.md

#### From review (part B)

*From review:* level high found 1 important (the read-back could turn a good run red on the Worker's list, up to 5 minutes old), fixed (6 reads, 60 s apart, with a test); the check pass (medium) found 0 important.

- review read: reviews/s804b-high.md findings 4/4 "The read-back reads the live list right after publish and can turn a good run red."
- review read: reviews/s804b-medium.md findings 0/0 "loop stops on the first read with no gaps, fails only after the 6th read"
- Applied #1 (`reviews/s804b-high.md`), fix commit d8eff2e7f, checked by `reviews/s804b-medium.md`.
- Skipped #2 (`reviews/s804b-high.md`): "The read-back passes silently when the list has no paid book" - small finding; only important findings go to the fixer.
- Skipped #3 (`reviews/s804b-high.md`): "Every preview file is now probed twice per paid book per run" - small finding; only important findings go to the fixer.
- Skipped #4 (`reviews/s804b-high.md`): "so neither runs the order of steps" - small finding; only important findings go to the fixer.

#### Small review findings (not fixed) (part B)

- .github/scripts/check-hidden-packs.mjs:204 the read-back passes when the list holds no paid book or its entries carry no `access` field; no shipped input does this (reviews/s804b-high.md #2)
- .github/scripts/publish-store-books.mjs:2355 every preview file is asked of the bucket twice per paid book per run (`ensurePreview`, then `assertPreviewInBucket`); costs run time, not correctness (reviews/s804b-high.md #3)
- .github/scripts/check-hidden-packs.test.mjs:309 the B1 wiring test and the B2 workflow test match source text, so neither runs the order of steps (reviews/s804b-high.md #4)

#### Not yet verified (part B)

- [session] B1's real bucket probe and B2's workflow step have not run in a `dino-store.yml` run yet; the first store run on a commit holding part B proves them. Checked 2027-01-01 about 18:25Z on the PC: `node .github/scripts/check-hidden-packs.mjs --read-back` against the live list passed (exit 0, every paid book).

#### For CLAUDE.md (part B)

- `.github/CLAUDE.md`: Before a paid book's `meta.json` goes up, every preview file is asked of the bucket (`assertPreviewInBucket`), and after the publish `check-hidden-packs.mjs --read-back` (read-only, also run by hand) reads the live list and fails the job when a paid book lacks `previewUrl` or a preview sound for a language in `audio`. (Slice 804: docs/plan/slices/804-dino-preview-keeps-its-sound.md)

#### For CLAUDE.md (lifted 2027-01-01)

- `.github/CLAUDE.md`, replacing the line that says the preview steps of `dino-store.yml` run last and never hold back a book (about line 202): A paid book's preview files (the package at the settled story version, and a preview sound for every language its `meta.json` lists) go to the private bucket in the per-book step, before that `meta.json`. A paid book whose preview cannot be built completely is not published in that run (replaces Slice 648 rule 2); other books are not held back. `upload-store-story.ps1` follows the same order. (`publish-store-books.mjs` `ensurePreview`; Slice 804: docs/plan/slices/804-dino-preview-keeps-its-sound.md)
- `worker/CLAUDE.md`, the free-preview line (about line 68): The two preview routes serve any version whose file is in the private bucket (paid books only; a missing file is 404), not only the version the list offers. `--preview-behind` and `--previews` no longer exist. (`worker/stories.ts` `previewHeld`; Slice 804: docs/plan/slices/804-dino-preview-keeps-its-sound.md)
- Also still describing the old design: the summary in `tools/dino/DinoReader.BookBuilder/PreviewPack.cs` (a code file) and `docs/plan/unverified.md` (about line 152).

#### Verification

- `node .github/scripts/test-map.mjs run` green.
- After the first store run with A and B: the live list read back shows preview sound for every paid book in every language, and the run's log shows each preview uploaded before its book's `meta.json`.
- On an Android phone or emulator with the released app: open the preview of one of the seven books and hear it. C is checked in the next app release: the count appears in `dino_usage` from a production build.

**Overlap:** Slice 800 also changes `publish-store-books.mjs` and `dino-store.yml`; build them one after the other.
