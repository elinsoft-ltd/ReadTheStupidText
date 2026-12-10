### Slice 536 — Draw any picture with ChatGPT (ads, flyers, store images)
**Product:** Dino

*2026-12-08 plan-cleanup check: keep open, not started. Start condition (Slice 535) is not met: its row says in progress, A, B, C and E's drawing part merged #1691, left D, F and E's Real-ESRGAN high-res step. `chatgpt-draw.md` and `chatgpt-grab.js` exist on origin/main; `combine-reference.ps1` and any Real-ESRGAN script do not yet (git ls-tree origin/main). The Decisions line below naming `gemini-draw` for high-res is superseded by the owner's 2026-12-08 choice (local Real-ESRGAN x4plus, see Why and Verification); build the high-res step with whatever 535 E lands.*

*2026-12-09 plan-cleanup check: keep open, not started, nothing to move out. Slice 535 row on origin/main still says in progress (left: D's high-res paragraph, E's Real-ESRGAN step, two live runs). `chatgpt-draw.md` and `chatgpt-grab.js` exist; `combine-reference.ps1` and any Real-ESRGAN script are still absent (git ls-tree origin/main). A, B and C are unbuilt. `**Starts after:** Slice 535` is a start condition, not a wait inside the work.*

*2026-12-09 (22:12) plan-cleanup check: keep open, not started, nothing to move out. Slice 535 row on origin/main: in progress; A, B, C, E's drawing part (#1691), D's Draw-with-ChatGPT prompts (#1697) and F merged; left D's High-res paragraph, E's Real-ESRGAN step and two live runs. No `chatgpt-picture` skill, `combine-reference.ps1` or Real-ESRGAN script on origin/main (git ls-tree). Work items A, B, C unbuilt.*

*Built, merged as PR #1807 (4422559f3), 2026-12-10; the live flyer run with the high-res copy is still owed (see Verification).*

**Starts after:** Slice 535 (the `chatgpt-draw` agent and `chatgpt-grab.js` it reuses).

**Touches:** `.claude/skills/chatgpt-picture/SKILL.md` (new), `.claude/agents/chatgpt-draw.md`, `.claude/skills/ad-builder/SKILL.md`, `.claude/skills/store-listing/SKILL.md`, `CLAUDE.md`, `docs/plan/slices/536-chatgpt-draw-any-picture.md`

## Why

Owner, 2026-12-07, asked whether ChatGPT drawing is for the Dino books only or for any picture (quoted as data): "for any picture". Slice 535 builds ChatGPT drawing (two signed-in Free accounts, switch on the limit, then a local Real-ESRGAN high-res copy, owner 2026-12-08) only inside the book illustrator.

## Decisions

- One small repo skill, `chatgpt-picture`: given a prompt, optional reference pictures and an output path, it runs the `chatgpt-draw` agent (own tab, the account switch and limit file from Slice 535, one attachment combined with `combine-reference.ps1`), then, when the brief asks for high resolution, the local Real-ESRGAN x4plus copy exactly as Slice 535 built it (`prompts.md` *High-res copy*; owner, 2026-12-08, replacing the earlier `gemini-draw` "redraw with higher resolution" idea). `combine-reference.ps1` does not exist: several references are attached as separate files.
- `chatgpt-draw` gains a non-book brief (no picture log stem, no line-70 overlay, no accepted-page guard); the book flow is unchanged.
- The ad maker (`ad-builder`) and store pictures (`store-listing` skill) draw their pictures through `chatgpt-picture` instead of by hand or by Gemini.
- Same limits as the books: Free accounts only, never pay, never ask for a sign-in; LIMIT stops with both reset times.

## Work

- [x] **A.** `chatgpt-picture` skill and the non-book `chatgpt-draw` brief (no script change: `gemini-step.ps1 save` without `-Stem/-Page` logs nothing and a path outside a book folder has no accepted-page guard; built, live flyer run still owed).
- [x] **B.** `ad-builder` and `store-listing` point at it for any picture they need.
- [x] **C.** `CLAUDE.md` *Where the rules live* gets the skill's line (index pass, 2026-12-10).

## Verification

- One live flyer picture drawn through `chatgpt-picture` with a Real-ESRGAN x4plus high-res copy, saved at 1792x2400 (or the size the brief asks), in the implementer's own tabs.
- The book tests (`node --test .claude/skills/create-dino-story/*.test.mjs`) still pass.
