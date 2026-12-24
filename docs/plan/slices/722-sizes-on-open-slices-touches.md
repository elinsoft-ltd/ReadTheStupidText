### Slice 722 — Every open slice says how many lines it changes in each file
**Product:** Shared

*In progress (claimed).*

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

- [ ] **1.** Run `python ~/.claude/skills/parallel-check/parallel_check.py D:/ReadTheStupidText --unsized` and write its count line into this file.
- [ ] **2.** For each slice it names, write the sizes into that slice's Touches lines by the rules above. All slice files go in this slice's one pull request (Markdown only).
- [ ] **3.** Run `--unsized` again on the branch and write its output into this file: `unsized: 0 entries in 0 slices`, plus the left-out lines. `parallel_check.py <repo> --check-slice <branch>` passes.

**Verification**

- `--unsized` on `origin/main` after the merge prints `unsized: 0 entries in 0 slices` and only left-out lines above it.
- Three slices picked at random from the pass: each written size is checked against the work items it was read from, and the three are named in this file.
