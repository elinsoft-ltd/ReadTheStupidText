### Slice 640 — ClaudeSkills tooling leftovers split from Slice 635
**Product:** Shared

*Planned 2026-12-13 (plan-cleanup, split out of Slice 635); not started.*

Split out of Slice 635 (a 58-item bag, past the 15-item rule of Slice 94). All work is in D:\ClaudeSkills (branch, PR, merge, then `install.ps1`). The item text and Verify lines are in Slice 635 under the same numbers; the slice file of 635 wins on wording. No outside waits.

## Work items

- [ ] 1. Slice 635 item 1 rest: the rule text and a `question-stop.mjs` check that a store-write question quotes a sentence that passed `store-publish-guard.mjs --check`.
- [ ] 2. Items 5, 6 (rest: skip a slice whose only open items wait on another slice), 15, 16, 18, 19, 20.
- [ ] 3. Items 28, 29, 31, 34, 35, 40, 41, 42, 45, 46, 47, 48.
- [ ] 4. Items 53, 57, 58 (re-enable `tests` and `tests-windows`; read `disabled_manually` on 2026-12-13), 59, 60, 62, 63, 64.
- [ ] 5. Items 66, 67, 70 (a `**Needs owner:**` line `next-slice.mjs` skips; not built, read 2026-12-13), 72-75, 77, 78, 80.

Item 2 of 635 (count owner messages since the assistant's last store question) joins this slice once the owner answers.

**Touches:** ClaudeSkills `skills/feedback-loop/`, `skills/run-all-waves/`, `skills/run-wave/`, `skills/plan-cleanup-check/SKILL.md`, `agents/ship-branch.md`
