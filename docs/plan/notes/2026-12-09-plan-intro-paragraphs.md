# Plan intro paragraphs moved out of plan.md (2026-12-09)

Moved verbatim from `plan.md` to keep it under 50 KB. Slice 555 is built (#1761).

## Context (original plan opening, moved verbatim)

The user wants a lightweight Windows 11 utility ("ReadTheStupidText") that reads text
aloud at a user-chosen speed (1x / 1.25x / 1.5x / 1.75x / 2x), with a tiny
control beside the clock for pause/resume and speed, that auto-reads selected
text where possible and falls back to a global hotkey for apps that don't
expose their selection (terminals, CLI, Claude Code). It must run at startup
and ship through the Microsoft Store. The shape was settled in `scope.md`;
this plan turns it into ordered, shippable vertical slices.

**Improvement batch (owner, 2026-12-09: "all", on a review of the plan, the history and the code; order decided by the planning session).** Started slices go first: 535 (uncommitted work in worktree `chatgpt-draw`; 482 is built, #1648). Then priority 1: 552 (reading code per feature; it lets 477, 484 and 485 run side by side). Priority 2, any order, they touch different files: 558 (555, 556, 557 and 560 are built). Priority 3: 561. (551, 553, 554, 559 and 562 are built.) The process rules and the nightly phone-check run are ClaudeSkills slices.

M3 starts with a listening page and waits on the user's listening verdicts. 154 (vowel marks) was dropped on 2026-11-03: store books get Gemini audio from plain text (Slice 246); the Three Little Pigs part (PR #470) stays. Decisions 155-159 (157 reverses 132).
