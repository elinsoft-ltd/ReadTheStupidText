# Slice 715 — Helper board reports under `agent-<id>` are refused on a slice card

**Product:** Shared

*Built and verified 2026-12-24; code merged as [agent-progress-board PR #321](https://github.com/ashkansirous/agent-progress-board/pull/321) (merge `a11cbf4`).*

**Analytics:** none: agent tooling only, no app change

**Touches:** agent-progress-board `scripts/hooks/session-done.mjs` (under 20 lines), `scripts/report-progress.mjs` (under 20 lines); ClaudeSkills `skills/run-wave/*.md`

**Untried:** a helper with a `Board parent:` slice card reporting under a step of that card (the cause below is read from transcripts, not reproduced). Tried 2026-12-24: it works (work item 3).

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

- [x] 1. probe: reproduce with one helper briefed with a `Board parent:` slice card, and read the exact `under_step` it sends.
  Reproduced 2026-12-24 on plugin `04ed7e4a1933`: an orchestrator session with its card bound started a background
  helper with `Board parent: readthestupidtext/slice-715` and `Board step: Build the slice`. The helper sent
  `under_step: agent-ab09f81e94e011d3c` and was refused ("is not a step of this task"). Cause confirmed: the start
  hook's text told it to use that row and overrode the brief, while an orchestrator session puts no agent rows on a card.
- [x] 2. Fix where the id comes from (agent-progress-board `scripts/hooks/session-done.mjs` / `report-progress.mjs`, or
   the ClaudeSkills brief's `Board step:`), so a helper with a `Board parent:` reports under a step of that card.
  - `plugin/scripts/hooks/session-done.mjs` `startContext` gives no row text in an orchestrator session. In other
    sessions the text says a brief with both `Board parent:` and `Board step:` wins, and `Board parent: none` means
    report nothing.
  - `plugin/scripts/report-progress.mjs`: `--key` without `--project` uses the key's project (a helper in another
    repo's worktree was refused for the folder's project).
  - Tests for both; `docs/clients.md` and `plugin/CLAUDE.md` updated.
- [x] 3. Verify: the same run reports with no refusal, and `get_item` on the slice card shows the helper's steps.
  Verified 2026-12-24: the installed plugin was updated to `a11cbf4544b0`; a fresh orchestrator session with the card
  bound started a background helper with the same brief. It sent `under_step: Build the slice`, was accepted, and
  `get_item` shows its two steps under that step. That run covered the orchestrator path; the text for other sessions
  and the `--key` project rule are covered by unit tests only. A session already open keeps the old hook until it
  restarts.

*Changed while building:* ClaudeSkills `skills/run-wave/*.md` (in *Touches*) needed no change: the brief's `Board step:`
is right as it is.

Checks: lint exit 0, typecheck exit 0, `npm test` exit 0 (vitest 1332, node 764).

## Review

- `D:/agent-progress-board-worktrees/reviews/s715-medium.md`: 1 important, 2 small, all fixed.
- `D:/agent-progress-board-worktrees/reviews/s715-check.md`: 0 important, 3 small.
- `D:/agent-progress-board-worktrees/reviews/s715-high.md`: 0 important, 2 small (run because the merge gate asks a high
  review for a PR in another repo).

#### From review

The skip check for these lines needs `--root D:/agent-progress-board-worktrees`: the review files are another repo's.

review read: `D:/agent-progress-board-worktrees/reviews/s715-medium.md` findings 3/3 "The new override sends a helper to a"

review read: `D:/agent-progress-board-worktrees/reviews/s715-check.md` findings 3/3 "The wording was there before the slice"

review read: `D:/agent-progress-board-worktrees/reviews/s715-high.md` findings 2/2 "replaces all of that step's children"

- Applied: medium #1 (the override sent a helper to a `Board step:` its brief may not have).
- Applied: medium #2 (the override also matched `Board parent: none`).
- Applied: medium #3 (the `session-done.mjs` file header).
- Skipped #1 (`D:/agent-progress-board-worktrees/reviews/s715-check.md`): "The wording was there before the slice" - small, so left unfixed: only important findings are fixed before the merge.
- Skipped #2 (`D:/agent-progress-board-worktrees/reviews/s715-check.md`): "in this public repo test names cite its own slices" - small, so left unfixed: only important findings are fixed before the merge.
- Skipped #3 (`D:/agent-progress-board-worktrees/reviews/s715-check.md`): "the raw key prefix is now sent as the project" - small, so left unfixed: only important findings are fixed before the merge.
- Skipped #1 (`D:/agent-progress-board-worktrees/reviews/s715-high.md`): "replaces all of that step's children" - small, so left unfixed: only important findings are fixed before the merge.
- Skipped #2 (`D:/agent-progress-board-worktrees/reviews/s715-high.md`): "still needs git: outside a repo, or on a git timeout, nothing is sent" - small, so left unfixed: only important findings are fixed before the merge.

#### Small review findings (not fixed)

- plugin/scripts/hooks/session-done.mjs:319 outside an orchestrator session, a brief with `Board parent:` for another card and no `Board step:` still gets the row id, so its steps can be refused (reviews/s715-check.md #1)
- plugin/scripts/report-progress.test.mjs:184 two test names cite "Slice 715" in the public repo (reviews/s715-check.md #2)
- plugin/scripts/report-progress.mjs:841 on a board with no projects list, the raw key prefix is sent as the project (reviews/s715-check.md #3)
- src/domain/steps.ts:638 there before this slice: a report under a step replaces other helpers' rows there (reviews/s715-high.md #1)
- plugin/scripts/report-progress.mjs:839 `--key` still needs a git folder and the docs do not say so (reviews/s715-high.md #2)
