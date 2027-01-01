### Slice 800 — Dino: rewording a shared spoken line uploads only the sound packs whose clips changed
**Product:** Dino

*In progress (2027-01-01): part A merged as PR #2982 (ed3cd9bb5), part B built in PR #2998. Approved work: the earlier hold ("starts only on build it") was the session's own, not the owner's; the owner asked why it was held (2027-01-01) and it is lifted.*

**Untried:** none

**Analytics:** none: build and publish tooling only, nothing a user sees, taps or chooses changes.

**Touches:** `tools/dino/DinoReader.BookBuilder/AudioPacks.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/ReaderCompatibility.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/BookCommands.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/Program.cs` (under 20 lines), `tools/dino/DinoReader.BookBuilder/PreviewPack.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/ReaderSchemaTests.cs` (over 20 lines), `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `.github/workflows/dino-store.yml` (under 20 lines), `.github/scripts/check-schema-packs.mjs` (over 20 lines), `.github/scripts/check-schema-packs.test.mjs` (over 20 lines), `.github/workflows/release-dino.yml` (under 20 lines), `.claude/skills/reader-schema-bump/SKILL.md` (over 20 lines), `tests/CLAUDE.md` (under 5 lines)

**Owner's words (2027-01-01),** after hearing that all 638 book sound files were being uploaded again because one shared sentence was reworded in 4 languages: "why does it need all the audio files remade?", then "but that means replacing the track for ending."

**Wanted result (the session's reading of those words):** rewording a shared spoken line (the ending line, the "Now, the story of" line) replaces only the clips that changed, and no book language whose clips did not change is rebuilt, uploaded again or holds back a release.

#### Why all 638 went up (read in the code 2027-01-01)

- A sound pack is one zip per book and language. The app downloads and installs it whole.
- `AudioPacks.Build` adds the reader fields to the pack's hash (`PackHash`: `content+4-3.2`) and writes them into the zip's `manifest.json`. A higher `ReaderSchema.Version` therefore gives every pack a new hash, a new version and a new zip, with every clip the same.
- The app never reads the fields inside the zip. It reads `Schema-version` and `Compatibility-Schema-Versions` from the store listing (`StoreCatalog`, `AudioPackStore`, `ReaderGate`, `StagedReaders`), which comes from each book's `meta.json`.
- The publisher treats a pack as behind only when its version is higher than the live one (`audioPacksBehind`), and already re-sends `meta.json` alone when only that differs (`runMetaRefresh`). The story package is not affected: `BookHash` leaves the reader fields out.
- Slice 795 (`795-dino-ru-uk-story-of-line.md`) changed 7 clips a book: `ru`, `uk`, `ro` (both lines) and `fi` (the "Now" line only).

#### Decision (the planner's proposal, not the owner's words)

**A pack's version follows its sound only; the reader numbers are listing data.** A pack whose clips did not change keeps its version, zip and listening track; only its book's `meta.json` is sent again. A changed language's pack goes up whole.

Reasons: no app change is needed, so released apps behave as they do now; the store already has the meta-only upload; 4 changed languages in 29 books are 116 packs instead of 638, plus 29 small listing files.

Rejected:
- **A reader number per language, or a "newer readers accept this" list in the app.** Released apps only know "my number is listed", so this helps no phone that has the app today and needs an app release.
- **Sending single clips instead of a whole pack.** The apps download one zip per book and language; it needs a new pack format and a new app, and released apps would still need the whole zip.
- **Not raising the number for a wording change.** A new app would then accept an old pack that has no clip for the new sentence.

**Safety kept.** A listing says "reader N reads this pack" only when (1) the live pack has the committed record's version and size, so the bytes are the ones that were checked, and (2) `check-audio` passes for the book with today's code (every sentence and spoken line has its clip) and `check-schema` proves every older number listed. A changed language keeps its old listing until its new zip is up, so a new app is not offered it and `ReaderGate` holds the book update on that phone.

**All proven older readers stay listed (planner's proposal).** Today only two back are listed, so the next raise would stop offering unchanged packs to reader 2 apps. List every older number from 2 that its frozen reader passes (the app and the Worker keep up to 10) and stop dropping rows from `versions.json`.

**Unchanged from today:** for a language whose clips did change, older apps are not offered the new pack and keep the one they have.

**A. The pack keeps its version when only the reader numbers change**
**Touches, part A:** `tools/dino/DinoReader.BookBuilder/AudioPacks.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/ReaderCompatibility.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/BookCommands.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/Program.cs` (under 20 lines), `tools/dino/DinoReader.BookBuilder/PreviewPack.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/ReaderSchemaTests.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/ReaderFields.cs` (new, over 20 lines)
**Waits for:** none

- [x] **A1.** The pack record holds two things: the listed reader fields (`schema`) and the fields written into its zip (a new one, absent on old records and then equal to `schema`). `Matches` and `Decide` compare the sound only (the part of the stored hash before `+`; no stored hash is rewritten). A rebuild of the same version writes the zip with the zip fields, so the bytes equal the published ones; the preview zip does the same. Tests: a raised number keeps version, bytes, zip bytes and listening track; one changed clip gives the next version with the new fields in the zip; a record from before this change is read the same.
- [x] **A2.** A command `reader-fields [<stem>...]` updates the listed fields of every pack record and `book.json` from the manifests alone: no clip is fetched and no zip or track is built. It refuses a language whose manifest lacks a clip for a sentence or spoken line of today's code, or whose sound no longer matches its record, and names it. Tests for each.
- [x] **A3.** The listed older numbers are every one from 2 that its frozen reader passes, at most 10. Test: at number 5 an unchanged pack lists 4, 3 and 2.

**B. The release waits only for what really changed**
**Touches, part B:** `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `.github/workflows/dino-store.yml` (under 20 lines), `.github/scripts/check-schema-packs.mjs` (over 20 lines), `.github/scripts/check-schema-packs.test.mjs` (over 20 lines), `.github/workflows/release-dino.yml` (under 20 lines), `.claude/skills/reader-schema-bump/SKILL.md` (over 20 lines), `tests/CLAUDE.md` (under 5 lines)
**Waits for:** A (uses its two record fields and `reader-fields`)

- [x] **B1.** A publisher mode `--refresh-readers`, run by `dino-store.yml` after `check-audio` and `check-schema` and before any book is built or uploaded: for each live book with a passing verdict it takes the live `meta.json`, changes only the two reader fields of each pack whose live version and size equal the committed record's, sends it if it differs, then updates the Worker's tables. It never touches a changed, unpublished or failing pack, never uploads a zip or track and never lowers a version. Tests for each of those, and that a later full run leaves the refreshed listing as it is.
- [x] **B2.** `schema-packs-gate` asks the live list again once a minute for up to 30 minutes (job limit raised to fit) before it fails, so the few minutes of B1 never fail a release. It still fails while a pack whose sound changed is not up, and names those. Tests with a list that becomes complete and one that never does.
- [x] **B3.** (`tests/CLAUDE.md` unchanged: the gate is not described there.) Rewrite `reader-schema-bump/SKILL.md`: steps 3 and 4 (keep every row); steps 5 and 6 (re-record, `build-audio --lang` and `build-listen` only for languages whose clips changed, `reader-fields` for all the others, no `--force` over the whole library, no new pack version expected for them); the paragraph "every store book must be rebuilt and published" and the gate paragraph. One line in `tests/CLAUDE.md` if what the release gate does changes there.

**The 240 minute limit.** Unchanged packs no longer use the book loop's upload time. The loop already stops starting books at 180 minutes and the next run goes on, so a change to every language's clips still needs more than one run, as today.

**Part A built (PR #2982, 2027-01-01).** `ReaderFields.cs` and the `reader-fields` command are new; the pack record gained `zipSchema`; the listed older numbers are every proven one from 2, newest 10.

- Reviews: one high (cloud), 0 important, 6 small (5 fixed, 1 skipped); one medium over the fixes, 0 important, 2 small.
- Small, left open: several `reader-fields` refusal paths have no test (real coverage problems, a same-size changed clip, a refused language's old `book.json` entry, the widened catch); a failure inside a frozen reader shows only `TargetInvocationException` (`ReaderFields.cs`).
- Proof on the real books with the number raised to 5 locally (not committed): `reader-fields` changed 0 of 660 packs' version, hash, size, listening length or track, only `schema` and `zipSchema`; 390 packs list 4, 3, 2, 150 list 4, 3 and 120 list 4; `check-schema`, `check-hidden-packs`, `check-audio` passed; `publish-store-books.mjs --audio-behind` against the live bucket printed nothing.
- Not verified: where a checkout holds only the LFS pointer of a zip, "the sound is unchanged" is proven by the stored zip size alone, so a same-size regeneration would pass. The real raise against the live `/api/stories` is still open (Verification, last line); the `--refresh-readers` dry run belongs to part B.

**Part B built (PR #2998, 2027-01-01).** `--refresh-readers` (there since Slice 801) now also raises the two reader fields of packs whose live version and size equal the committed record, only in books with a complete audio verdict; `schema-packs-gate` asks once a minute, up to 31 asks, job limit 40 minutes; the `reader-schema-bump` skill is rewritten; `tests/CLAUDE.md` is unchanged (the gate is not described there).

- Review: one high (cloud), 0 important, 4 small, not fixed (listed below). No second review.
- Proof (on the PC, read-only against the live list, number raised to 5 locally, not committed): `reader-fields` refused 0 of 682 packs, `check-audio` (682 manifests) and `check-schema` (682 languages) passed; `--refresh-readers --dry-run` names 31 `meta.json` and no pack; the same function over the live list raised 682 packs to 5 (lists [2,3,4] or [1,2,3,4]), changed 0 version, size or listening track and took away 0 older readers. At today's number 4 (records as before the raise) it would send 0 `meta.json`. `publish-store-books.mjs --audio-behind` was not rerun.
- Known limit: `dino-store` runs share one queue, so when a long publish is already running at a raise, the release gate can still fail after 30 minutes and the failed jobs are rerun.
- Not verified: a real raise against the live `/api/stories` (Verification, last line), and the next `dino-store` run with this code.

**Not in this slice:** the Slice 795 upload now running. A pack it has already published stays as it is.

**Verification:**
- `node .github/scripts/test-map.mjs run`.
- In a worktree with the books pulled (`content.mjs pull --own`): with the number raised by one locally and nothing else changed, `reader-fields` changes no pack version, size or track, and `check-schema` passes; then `publish-store-books.mjs --audio-behind` prints nothing. The local raise is not committed.
- `--refresh-readers --dry-run` against the live list names only `meta.json` files and no pack.
- At the next real raise, read `https://dinoreader.sirous.uk/api/stories`: unchanged languages keep their version and list the new number; record the count of uploaded packs and the run time here.

#### Small review findings (not fixed)
- `.github/scripts/check-schema-packs.mjs:74` the retry also repeats failures that cannot heal (reviews/s800b-high.md #1)
- `.github/workflows/release-dino.yml:363` worst case 61 minutes against a 40 minute job limit when the list endpoint hangs (reviews/s800b-high.md #2)
- `.github/scripts/publish-store-books.mjs:1934` the merged older-reader list is not capped at 10 and its order can flip (reviews/s800b-high.md #3)
- `.github/scripts/publish-store-books.mjs:2028` `audio-cast.json` is parsed once per pack (reviews/s800b-high.md #4)

#### From review
- review read: D:/ReadTheStupidText-worktrees/reviews/s800b-high.md findings 4/4 "the retry loop also retries failures that cannot fix themselves"
