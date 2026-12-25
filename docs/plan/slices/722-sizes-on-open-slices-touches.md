### Slice 722 — Every open slice says how many lines it changes in each file
**Product:** Shared

*Built 2026-12-24, merged as PR #2448 (1e9940673); docs only.*

*Planned 2026-12-24 (owner's ask; the same pass in ClaudeSkills is its Slice 579).*

**Untried:** none

**Touches:** `docs/plan/slices/*.md` (under 20 lines)

**Migrations:** none

**Starts after:** ClaudeSkills Slice 579. It uses that slice's `--unsized` listing.

**Why.** The night picker lets two parts run side by side unless both change the same file by more than 20 lines, and reads the size from each Touches entry (ClaudeSkills Slice 572 part C). An entry with no size counts as over 20 lines, so a slice planned before that rule holds other slices more than it needs to. Read from `origin/main` on 2026-12-24: of this repo's 29 open slices, 4 have a size on a Touches line (a rough count per slice file; item 1 gives the exact one per entry).

Owner, 2026-12-24: "do you need a planner to go through the existing slices so you know how many lines will be affected and for which files?" and, asked whether to write a slice for one pass that adds a size to every Touches entry of the open slices that have none: "do it".

**Decided by the planning session (not put to the owner)**, the same rules as ClaudeSkills Slice 579:

- Only entries that name one file get a size; a glob or a folder entry is left as it is (the picker never drops a glob for its size).
- A slice or part with an open pull request or a worktree with changes is left out (today: Slice 704e, PR 2380, and Slice 654 part 8, PR 2371): the picker uses its real changed lines, and its branch owns its slice file. A built part is left out too.
- A size is an estimate read from the slice's own work items and the file on `origin/main`: an exact number when the items spell the change out, else `(under 20 lines)` or `(over 20 lines)`. A new file gets the length it is expected to have. When the items do not say enough to tell, the entry gets `(over 20 lines)` written out, so it reads as judged.
- Nothing else on a Touches line changes: no path added, removed or reordered, `(new)` and the prose kept; the size goes after `(new)` when both are there.
- This is one docs pass over many slice files, like a plan cleanup, so it edits other slices' files on purpose; it edits only their Touches lines. `book-plan.md` is not read or edited.
- Estimating is reading, so the building agent does it itself, one slice at a time, and writes each slice's sizes before reading the next.

**Work**

- [x] **1.** Run `python ~/.claude/skills/parallel-check/parallel_check.py D:/ReadTheStupidText --unsized` and write its count line into this file.
  - `unsized: 417 entries in 22 slices` (read on the PC on 2026-12-24 from `origin/main`).
- [x] **2.** For each slice it names, write the sizes into that slice's Touches lines by the rules above. All slice files go in this slice's one pull request (Markdown only).
- [x] **3.** Run `--unsized` again on the branch and write its output into this file: `unsized: 0 entries in 0 slices`, plus the left-out lines. `parallel_check.py <repo> --check-slice <branch>` passes.
  - On the branch, 2026-12-24 (the script reads `origin/main`, so a throwaway wrapper made it read the branch's slice files): `unsized: 0 entries in 0 slices`. Left out: 722 (PR #2448), 654 (PR #2371), 704e (PR #2380), 720a (PR #2441), 720c (PR #2444), 720e (PR #2447), and the built parts 664a to 664f and 720b.
  - `--check-slice feat/s722` exits 0, after the repairs under *Entries the check refused*.

#### The pass

Done by the cloud worker on 2026-12-24, one slice at a time, each size judged from that slice's open work items.

- Entries sized: 409 of the 417 rows (22 slices: 713, 633, 686, 715, 504, 498, 444, 664, 701, 698, 622, 596, 414, 480, 486, 672, 718, 704, 709, 710, 712, 716). The other 8 rows are words, below.
- Words whose backticks were removed (no size): `Store_AgeUpTo5`, `Store_Age6To8`, `Store_Age9To12`, `Shelf.Ages35`, `ages(3, 5)` (all Slice 504), `dino_wait` (498), `hi` (664 part G), `Save-Clip` (480). No other listed word was found that is not a file.
- Check script (outside the repo): all 417 rows now match the size regex on the right slice or part line (or are an unbackticked word), and every changed line outside this file is a Touches line equal to its old text once sizes and the removed backticks are taken away.
- Unsure entries:
  - Slice 504: nearly all of it is built; the remaining Part B work is device runs and retakes, so built entries got `(under 20 lines)` rather than a count of 0. The iOS Sonos link fix (error 115) has no known cause, so `SonosLinkPage.xaml.cs` got `(over 20 lines)`. `AppResources.cs` and a second `worker/sonos-labels.ts` appear inside the prose note on the `App.xaml.cs` entry; the list counted them as entries, so each got a size there.
  - Slice 498 (PNG files): binary pictures have no line count; the remaining work does not change them, so `(under 20 lines)`.
  - Slice 596: items 1 to 3 moved to 701 or dropped, so the `FirstBooksPage*` and onboarding entries got `(under 20 lines)`; the real work left is items 4 to 11.
  - Slices 701 and 698: nothing is built; sizes come from each part's items, and the slice-wide line is `(over 20 lines)` wherever two parts both change the file. Where only one part changes it, the slice-wide size follows that part.
  - Slice 704: the slice-wide line holds `TurkishRules.cs` and `HeadingText.cs`, which only part E (left out, PR #2380) touches; both got `(under 20 lines)` from items E1 and E2.
  - Slice 414: the keyword line is replaced, so `(2 lines)` (one deleted, one added).
  - Slice 622: the cause of the stuck text updates is not known, so `BookUpdater.cs` and `StagedBookUpdates.cs` got `(over 20 lines)`.

Entries the check refused (it reads every Touches line a branch edits, so old faults on those lines had to be repaired too, beyond "nothing else changes"; no path was dropped from the text):

- Slice 480: `tools/dino/promo/store-landscape/` (README.md, index.html, meta.json, assets/) and `tools/dino/promo/youtube/` are gone from this repo. The five entries lost their backticks, and the three sizes written for them, and now say they are in `D:\DinoMarketing`. That leaves 406 sized entries.
- Slice 486: `src/Dino/DinoReader.Core/` got `(whole folder: the files are not chosen yet)`.
- Slice 504: `docs/store-listings/dino/` and `docs/store-listings/screenshots/dino/` (twice) got a `(whole folder: <reason>)` note.

Random re-check (Python `random.sample`) of three slices, each size read again against the work items:

- Slice 718: `release-dino.yml` over 20 (item 1's schema check plus item 4's job split or cap change); `test-map.mjs` under 20 (item 3 only checks the copy, 707 owns it); the skill file and `unverified.md` under 20 (a few lines each). No change needed.
- Slice 480: items 1, 2 and 2a are built and items 3 to 6 are runs, renders and the ids written into Slice 291, so every entry stays `(under 20 lines)`; `Save-Clip` is a function name, backticks removed. No change needed.
- Slice 504: the built items (1 to 8b) leave no code to write; B1 to B4 and B6 are runs, retakes and a push stop. Only `SonosLinkPage.xaml.cs` is over 20 (open item, cause unknown). The `.maestro` store-shot flows keep under 20 (the Duo hook line). No change needed.

**Verification**

- `--unsized` on `origin/main` after the merge prints `unsized: 0 entries in 0 slices` and only left-out lines above it.
- Three slices picked at random from the pass: each written size is checked against the work items it was read from, and the three are named in this file.
