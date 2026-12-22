### Slice 707 — The test picker here follows ClaudeSkills Slice 564: junk files select nothing, every run is logged, a second start waits
**Product:** Shared

*Planned (new 2026-12-22, owner ask after night 2026-12-21-2247; no outside waits).*

**Untried:** none

**Touches:** `.github/scripts/test-map.mjs`, `.claude/test-map.json`, `tests/CLAUDE.md`

**Migrations:** none

**Starts after:** ClaudeSkills Slice 564 parts A, B and C (they change the program this repo copies).

**Why.** `.github/scripts/test-map.mjs` is a byte copy of the owner's `skills/test-map/test-map.mjs`, and `.github/scripts/test-map-copy.test.mjs:13-20` fails on this PC whenever the two differ. ClaudeSkills Slice 564 changes the program in three parts, from the owner's answers of 2026-12-22 after the night 2026-12-21-2247 (read that morning; run counts are from a text search of the session transcripts and are approximate):

- The picker was started 5 to 12 times per slice here (498: 12, 699e and 699f: 8 each), and the record keeps only the last result per group, so nobody could say how many test cases a slice ran.
- A file no list line matches selects every group. This repo's list already has hand-written lines for that (`**/*.md` is `none`, `s3.log` is `none`).

**Decisions.** The owner's answers are quoted in ClaudeSkills Slice 564 (`docs/plan/slices/564-test-runs-junk-files-hand-typed-tests-run-log.md` there). For this repo: Markdown and `.txt` files carry no behaviour, so the list does not set `textNeedsTests`; the owner: "For normal projects, .md and .text files as well".

**Work items**

- [ ] **1.** Copy the program from ClaudeSkills after its Slice 564 parts A, B and C have merged (one copy when all three are in, or one per part if a part merges alone and the copy test is red). `test-map-copy.test.mjs` passes.
- [ ] **2.** Read every list line that names a picture, a video, a log or a text file and keep each one a test really reads (`site/dino/icon.png`, `docs/store-listings/screenshots/dino/play-feature-graphic.png`, `tools/dino/icon/old-icon-hashes.txt` and the like): a line that names the file wins over the new file-type rule, so those tests keep running. Remove the lines the rule now covers (`**/*.md`, `s3.log`) only when `test-map.mjs check` and `pick` give the same answer without them; write here which lines went.
- [ ] **3.** `tests/CLAUDE.md`: one line each for the run log (`<worktrees>/reviews/<worktree>-tests.log.jsonl`), the file types that select nothing, and "a second start waits for the running one".
- [ ] **4.** Measured and written here, before and after the copy: `test-map.mjs pick --files` for (a) one stray `tmp.log` beside one changed `Store*.cs` file, (b) `site/dino/icon.png`, (c) one new `.png` under `docs/store-listings/screenshots/` that no line names. Expected after: (a) only the store file's groups, (b) the same groups as before, (c) no group.

**Verification.**

- `node --test .github/scripts/test-map-copy.test.mjs` passes on this PC.
- `node .github/scripts/test-map.mjs check` exits 0.
- Item 4's three before and after results.
- One real `test-map.mjs run` in a slice worktree writes a line to the run log with test-case counts for a `dotnet test` group and a `node --test` group.
