### Slice 516 — Dino: picture tooling nits left over from Slice 499 reviews
**Product:** Dino

*Built 2026-12-06, merged as PR #1570 (c40f51652, `[skip ci]` batch merge, not yet released). 87 node tests pass (`reviews/s516-suite.md` PASS).*

**Touches:** the files below under `.claude/skills/create-dino-story/` and `.claude/agents/gemini-draw.md`, plus `.claude/agents/dino-story-illustrator.md`, `.claude/skills/create-dino-story/SKILL.md` and the `*.test.mjs` files of `picture-files`, `gemini-grab` and `illustrator-usage` (premise check 2026-12-06; Slice 499's code is merged, only its measuring runs are left).

## Work
- [x] 1. `picture-files.ps1` Install-Candidate: back up and delete an older picture with a different extension only after the candidate move succeeded.
- [x] 2. `picture-files.ps1` `pass`: refuse a candidate not starting with `cand-` (as `fail` does); `-Candidate 3.jpg -Name 4` currently renames installed page 3.
- [x] 3. SKILL.md picture-files call (about lines 343-349): one command line in SKILL.md and the illustrator file, including `-BackupFolder`, `-Group`, `-UserAskedRedo`.
- [x] 4. `gemini-grab.js` (~313-327): store the chat key in `window.__draw`; `__resumeDraw` refuses when it differs.
- [x] 5. `gemini-draw.md` (~33,46): pass the account actually drawn with to `gemini-step.ps1 save -Account` and add it to the answer line.
- [x] 6. `illustrator-usage.mjs` (~70-84): count pictures from distinct byte sizes or SAVED lines; default `run.role` to 'illustrator'.
- [ ] 7. (planned, from Slice 520 item 29; review high finding 4 below was skipped as pre-existing but it is a data-loss path) `picture-files.ps1` Install-Candidate: write the new `<Name>.small.jpg` to a temp name first, move the picture, and only then swap the temp name over `<Name>.small.jpg`, so a failed picture move leaves the old picture with its own small copy. Test in the matching `*.test.mjs` that makes the picture move fail and asserts the old `<Name>.small.jpg` is untouched (it fails against the current overwrite-first code).

Each with a test in the matching `*.test.mjs`.

#### From review

review read: reviews/s516-high.md findings 8/8 "## 1. gemini-grab.js:317, important: valid `__resumeDraw` refused on a prefixed chat path"; 6 fixed, 2 skipped (below).
review read: reviews/s516-medium.md findings 4/4 "`__resumeDraw` adopts a chat only for `/app` to `/app/<id>`"; 4 nits, none applied (all skipped below).

- Skipped #4 (`reviews/s516-high.md`): "`Move-Item $companions.Small -> $targetSmall -Force` overwrites the old `<Name>.small.jpg`; if the picture move fails, the catch moves that file back to `cand-*.small.jpg`, so the old picture is left unpaired (its small copy only in `previous/`)." - pre-existing behaviour, not in this slice's Work items.
- Skipped #8 (`reviews/s516-high.md`): "The illustrator's steps do not say what to do with it (e.g. use it as the next brief's `account` for the group, or report it), while step 26 says a prompt with an attached picture never moves to `elinsoftuk`." - Work item 5 asks for the account field in the SAVED line as written; the caller's log reads it.
- Skipped #1 (`reviews/s516-medium.md`): "Exit 1 (FAILED) after the new picture is already installed." - the answer line says the picture is installed and the caller retries the cleanup, so skipping the overlay cleanup there is intended.
- Skipped #2 (`reviews/s516-medium.md`): "`account <account>` suffix defined loosely while step 6 hard-codes `elinsoftuk`" - a nit; the step 6 text is the contract.
- Skipped #3 (`reviews/s516-medium.md`): "`__resumeDraw` adopts a chat only for `/app` to `/app/<id>`" - that narrow rule is intended (the `/u/1/app` form is covered by the high #1 fix).
- Skipped #4 (`reviews/s516-medium.md`): "two pictures with equal byte count count as one" - accepted: it can count one picture low in cost stats only, and the stats are an estimate.

#### Not yet verified
- [owner] The next real Gemini draw run confirms gemini-draw's loader hash `0bea07ad` and the resume on a `/u/1/app` tab.
