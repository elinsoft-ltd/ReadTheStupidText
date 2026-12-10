### Slice 602 — The ChatGPT drawing agent refuses a book picture whose prompt or pictures break the skill's template
**Product:** Dino

**Touches:** `.claude/skills/create-dino-story/check-chatgpt-brief.mjs` (new), `.claude/skills/create-dino-story/check-chatgpt-brief.test.mjs` (new), `.claude/agents/chatgpt-draw.md` (step 1 runs the check)

**Why.** Owner, 2026-12-10, Ali Baba cover: "are you not using the fucking illustration skill that I clearly changed for chatgpt? I had 2 back and forth until I got the proper image out!" and "how the fuck should I make sure you dont make the same fucking mistake? how do I fix it". A session skipped `create-dino-story` and wrote its own cover prompts twice: one with medium words, one attaching the rough ChatGPT cover as "keep this picture". Both broke rules already in `prompts.md` *Draw with ChatGPT* (the "copy of a copy" note). A memory line did not stop it; every book picture passes through `chatgpt-draw`, so the check goes there.

**Decisions.**
- Decided by this plan: the check runs only for book briefs (no `kind: non-book` line); non-book pictures (`chatgpt-picture` skill) are not checked.
- Decided by this plan: a failed check sends nothing to ChatGPT; the agent answers `FAILED template: <every reason>`. No override flag.
- The rules checked are the ones `prompts.md` *Draw with ChatGPT* already states; this slice adds no new style rule.

**Work.**
- [ ] 1. `check-chatgpt-brief.mjs <brief file>`: reads the brief and its prompt file; prints `OK` (exit 0) or one `FAIL <reason>` line per problem (exit 1):
  - the first `attach` file is not, by bytes hash, a picture in the book's `content/dino/<stem>/high-res/` (so a copy in an upload folder still passes), or that page's latest saved picture-log row has `model` ChatGPT;
  - any `attach` file matches, by hash, the book's `cover.jpg`, `back-cover.jpg`, their `high-res/` copies, or a `cand-*.jpg` in the brief's `out` folder;
  - any later `attach` file is not, by hash, a file under the book's `characters/`;
  - the prompt does not start with the template's first sentence (read from `prompts.md` at run time, not copied), or contains a medium word: `watercolour`, `watercolor`, `pencil`, `paper texture`, `wash`, `washes`, `crayon`, `gouache` (whole words, any case);
  - more than 6 attachments.
- [ ] 2. `check-chatgpt-brief.test.mjs` (node --test): a passing brief (Gemini page + sheets + template prompt) and one failing case per rule, including the two Ali Baba briefs of 2026-12-10 (g9: medium words; g10: the approved cover attached) as fixtures in the test.
- [ ] 3. `chatgpt-draw.md` step 1: for a book brief, run `node .claude/skills/create-dino-story/check-chatgpt-brief.mjs <brief file>` before any tab is opened; any `FAIL` answers `FAILED template: <the FAIL lines>`. The brief gains a `brief file:` line (the caller saves the brief to a file first).
- [ ] 4. `node --test .claude/skills/create-dino-story/` green.

**Not yet verified.**
- The next real book picture drawn after merge passes the check (read its picture-log row).
