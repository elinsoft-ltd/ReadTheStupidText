# Slice 715 — Helper board reports under `agent-<id>` are refused on a slice card

**Product:** Shared

*Planned (new 2026-12-23, plan cleanup); not started.*

**Touches:** agent-progress-board `scripts/hooks/session-done.mjs` (under 20 lines), `scripts/report-progress.mjs` (under 20 lines); ClaudeSkills `skills/run-wave/*.md`

**Untried:** a helper with a `Board parent:` slice card reporting under a step of that card (the cause below is read from transcripts, not reproduced)

## Why

A helper agent is told at SubagentStart to report with `under_step: agent-<id>`, the row the hook puts on the
session's card. A helper whose brief says `Board parent: <project>/slice-<N>` sends that id to the slice card,
where no such row exists, so the report is refused and its steps never reach the board. This fired the old
*Watch (board step refusal)* line (was Slice 515 item 8).

Seen (session transcripts, read 2026-12-23):

- agent `a927653afb2a80302`, key `readthestupidtext/slice-664`, 2026-12-22T07:46Z: `under_step "agent-a927653afb2a80302" is not a step of this task; known ids: 664d, ...`
- agent `a98882fc89908dcdc`, `Board parent: readthestupidtext/slice-646`, 2026-12-22: same refusal; `known ids: claim, build, review, device, ship`

The cause above is read from those two transcripts and `session-done.mjs` (`startCard`); it is likely, not yet
reproduced. The old fix (send the full step list first, Slice 51 item 2) does not cover it: both cards had their
step list.

## Work

1. probe: reproduce with one helper briefed with a `Board parent:` slice card, and read the exact `under_step` it sends.
2. Fix where the id comes from (agent-progress-board `scripts/hooks/session-done.mjs` / `report-progress.mjs`, or
   the ClaudeSkills brief's `Board step:`), so a helper with a `Board parent:` reports under a step of that card.
3. Verify: the same run reports with no refusal, and `get_item` on the slice card shows the helper's steps.
