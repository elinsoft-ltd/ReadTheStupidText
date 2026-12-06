### Slice 516 — Dino: picture tooling nits left over from Slice 499 reviews
**Product:** Dino

*In progress (wave 2026-12-06), draft PR.*

**Touches:** the files below under `.claude/skills/create-dino-story/` and `.claude/agents/gemini-draw.md`, plus `.claude/agents/dino-story-illustrator.md`, `.claude/skills/create-dino-story/SKILL.md` and the `*.test.mjs` files of `picture-files`, `gemini-grab` and `illustrator-usage` (premise check 2026-12-06; Slice 499's code is merged, only its measuring runs are left).

## Work
- [ ] 1. `picture-files.ps1` Install-Candidate: back up and delete an older picture with a different extension only after the candidate move succeeded.
- [ ] 2. `picture-files.ps1` `pass`: refuse a candidate not starting with `cand-` (as `fail` does); `-Candidate 3.jpg -Name 4` currently renames installed page 3.
- [ ] 3. SKILL.md picture-files call (about lines 343-349): one command line in SKILL.md and the illustrator file, including `-BackupFolder`, `-Group`, `-UserAskedRedo`.
- [ ] 4. `gemini-grab.js` (~313-327): store the chat key in `window.__draw`; `__resumeDraw` refuses when it differs.
- [ ] 5. `gemini-draw.md` (~33,46): pass the account actually drawn with to `gemini-step.ps1 save -Account` and add it to the answer line.
- [ ] 6. `illustrator-usage.mjs` (~70-84): count pictures from distinct byte sizes or SAVED lines; default `run.role` to 'illustrator'.

Each with a test in the matching `*.test.mjs`.
