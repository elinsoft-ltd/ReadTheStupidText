### Slice 602 — The ChatGPT drawing agent refuses a book picture whose prompt or pictures break the skill's template
**Product:** Dino

*Built 2026-12-10, merged as PR #1856 (37c31ae); not yet verified in a real book run (see Not yet verified).*

**Touches:** `.claude/skills/create-dino-story/check-chatgpt-brief.mjs` (new), `.claude/skills/create-dino-story/check-chatgpt-brief.test.mjs` (new), `.claude/agents/chatgpt-draw.md` (step 1 runs the check)

**Why.** Owner, 2026-12-10, Ali Baba cover: "are you not using the fucking illustration skill that I clearly changed for chatgpt? I had 2 back and forth until I got the proper image out!" and "how the fuck should I make sure you dont make the same fucking mistake? how do I fix it". A session skipped `create-dino-story` and wrote its own cover prompts twice: one with medium words, one attaching the rough ChatGPT cover as "keep this picture". Both broke rules already in `prompts.md` *Draw with ChatGPT* (the "copy of a copy" note). A memory line did not stop it; every book picture passes through `chatgpt-draw`, so the check goes there.

**Decisions.**
- Decided by this plan: the check runs only for book briefs (no `kind: non-book` line); non-book pictures (`chatgpt-picture` skill) are not checked.
- Decided by this plan: a failed check sends nothing to ChatGPT; the agent answers `FAILED template: <every reason>`. No override flag.
- The rules checked are the ones `prompts.md` *Draw with ChatGPT* already states; this slice adds no new style rule.

**Work.**
- [x] 1. `check-chatgpt-brief.mjs <brief file>`: reads the brief and its prompt file; prints `OK` (exit 0) or one `FAIL <reason>` line per problem (exit 1):
  - the first `attach` file is not, by bytes hash, a picture in the book's `content/dino/<stem>/high-res/` (so a copy in an upload folder still passes), or that page's latest saved picture-log row has `model` ChatGPT;
  - any `attach` file matches, by hash, the book's `cover.jpg`, `back-cover.jpg`, their `high-res/` copies, or a `cand-*.jpg` in the brief's `out` folder;
  - any later `attach` file is not, by hash, a file under the book's `characters/`;
  - the prompt does not start with the template's first sentence (read from `prompts.md` at run time, not copied), or contains a medium word: `watercolour`, `watercolor`, `pencil`, `paper texture`, `wash`, `washes`, `crayon`, `gouache` (whole words, any case);
  - more than 6 attachments.
- [x] 2. `check-chatgpt-brief.test.mjs` (node --test): a passing brief (Gemini page + sheets + template prompt) and one failing case per rule, including the two Ali Baba briefs of 2026-12-10 (g9: medium words; g10: the approved cover attached) as fixtures in the test.
- [x] 3. `chatgpt-draw.md` step 1: for a book brief, run `node .claude/skills/create-dino-story/check-chatgpt-brief.mjs <brief file>` before any tab is opened; any `FAIL` answers `FAILED template: <the FAIL lines>`. The brief gains a `brief file:` line (the caller saves the brief to a file first).
- [x] 4. `node --test .claude/skills/create-dino-story/` green.

**Changed while building.**
- Built; 189 node tests pass (`node --test .claude/skills/create-dino-story/`).
- Also edited `.claude/agents/dino-story-illustrator.md` line 20 (outside *Touches*, required by item 3): it saves each ChatGPT book brief to a file and adds the `brief file:` line.
- Cover and back-cover prompts must start with the template's first sentence ("This is a new page for an existing children's picture book."). The real Ali Baba cover prompt did not, so the check refuses those until the cover prompt starts with it.
- LFS pointer files are compared by their sha256 `oid`.
- A bad picture-log line or a missing `prompts.md` prints `FAIL internal error`.
- Step 0 of `chatgpt-draw.md` answers `FAILED template: check did not run: ...` when the check itself breaks.

## Review
**From review:**
- review read: `reviews/s602-high.md` findings 6/6 "The checker's medium-word list rejects the template's own text"
- High: 6 findings, all fixed.
- review read: `reviews/s602-medium.md` findings 8/8 "Check silently passes when a page has no saved row with a model"
- Medium: 8 findings; fixed #3 and #8; the rest skipped:
- Skipped #1 (`reviews/s602-medium.md`): "check-chatgpt-brief.mjs:78-87, important. Image 1 refused when newest named" - the slice spec states this rule.
- Skipped #2 (`reviews/s602-medium.md`): "check-chatgpt-brief.mjs:78-79, important. Check silently passes when a page has no" - the slice spec states this rule.
- Skipped #4 (`reviews/s602-medium.md`): "check-chatgpt-brief.mjs:91-97, important. Candidate scan hashes every cand-*.jpg in the out" - the slice spec states this rule.
- Skipped #5 (`reviews/s602-medium.md`): "check-chatgpt-brief.mjs:15-17,111-116, important. Medium-word scan rejects words used to deny them" - the slice spec states this rule.
- Skipped #6 (`reviews/s602-medium.md`): "check-chatgpt-brief.mjs:33-39, nit/important. parseBrief takes any" - the slice spec states this rule.
- Skipped #7 (`reviews/s602-medium.md`): "check-chatgpt-brief.mjs:57-61, nit. Relative attach resolved against the upload folder before" - the slice spec states this rule.

**Not yet verified.**
- The next real book picture drawn after merge passes the check (read its picture-log row).
- The illustrator writes the `brief file:` line correctly in a real run.
