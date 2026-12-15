### Slice 659 — Night 2026-12-15-1837 tooling follow-ups (ClaudeSkills code, found by the feedback loop)

**Product:** Shared

**Touches:** none in this repo; every item edits `D:\ClaudeSkills` (build each in a ClaudeSkills worktree and PR; this slice file only records them).

*Planned 2026-12-15 by the feedback loop (`docs/plan/notes/2026-12-15-1837-feedback-loop.md`); not started. Entry numbers are digest entries `[N]`.*

**Work:**
- [ ] 1. A live-checks session that still has todo lines must not end before its stop time: a Stop hook or a driver check (stop time is prompt text only today, `skills/run-all-waves/run-all-waves.ps1` near lines 1219 and 1240). The final session stopped at about 21:10 with 595 lines open and a 21:58 stop time; a debug build of the released commit counts as source-equal, yet "none were attempted" ([321], [322], [366]). Verify: a test session with open lines is refused a stop before the time.
- [ ] 2. Reports and PR bodies say "N of M lines tried, the rest not tried because ...", never "no further reachable line was left" with lines open (PR #2079 said it; [322], [366]).
- [ ] 3. `skills/run-wave/watch-agents.mjs` `primaryCheckout(cwd)` (about lines 999-1003) falls back to the cwd outside a repo and then makes `C:\Users\ashka-worktrees\watch` (EPERM, [99]). Refuse with a clear message or take `--repo`; add a test.
- [ ] 4. Housekeeping clears leftovers: worktree `lc-final` (PR #2079 merged), the empty held folder `plcu1900`, `scratch606` ([415], [641]-[644]).
- [ ] 5. Build Slice 106 item 18 (a brief naming a script that does not exist is refused: `.github/scripts/line-endings.mjs`, `run-wave/push-branch.mjs` were named wrongly, [498], [285]) and make `agents/run-checks.md` step 0a unconditional (a run-checks agent said hygiene "was not requested", [235], [246]).
- [ ] 6. Build Slice 106 item 23(a): a CI workflow wait is a named route, so a denied `gh run view` is not handed to a subagent and a "wait for it to finish" brief does not dodge the 10-minute cap ([227], [233], [234], [251], [308]).
- [ ] 7. `skills/plan-cleanup/SKILL.md` gets a brief template with a `Context:` line, so `plan-not-needed:` is never filled with numbers the brief does not name (6 hook round trips, [123]-[126], [574]-[608]).
- [ ] 8. Slice 122's five small findings that sit only in `reviews/s122-fixes-medium.md` (phantom background id from tool_result text, a status outside the five known never clears an id, SendMessage re-wake not tracked, duplicated helpers, missing test cases) move into `docs/plan/small-findings.md` (ClaudeSkills; Slice 121 item 15 plans that backlog, now 69 open lines, not 51).
- [ ] 9. Slice 122 item 4 ("only owner steps left" skip): the slice text says `[owner]` or `**You:**` anywhere on the item line, the code needs the tag right after the box; Slice 640's leftovers (items 18, 19) sat inside a larger unticked item, so 640 was probably not skipped. Align text and code, and add a test with Slice 640's real shape ([930], [1217], [1235]). Also correct the claim that all 11 small findings "fail to block rather than block wrongly": Slice 122 lines 54 (#7) and 56 (#9) are wrong blocks ([1221], [1239], [1451]).
- [ ] 10. The status-line drift (`~/.claude/settings.json` statusLine differs from `home/settings.json`) is not cleared by `install.ps1` (it ran and the drift stayed). Decide which wins, fix `docs/plan/unverified.md` line 1223 (the owner step cannot clear it) ([1225], [1243]).
- [ ] 11. Plan and build must not share a worktree race: merge the plan PR before the build worktree gets the slice file (push-branch refused "COLLISION slice 122", [595]); add the rule to `run-wave` or make `push-branch.mjs` print the fix.
- [ ] 12. The Stop hook that demands a clock read when a message quotes a time from an old log must skip a time quoted from a log, and a forced reply is not re-sent in full ([745], [758], [1444], [1451]).
- [ ] 13. The `update-docs` agent says it ran a docs lint that does not exist (`question-stop.mjs --lint-docs`) and the PR body ticks it ([1403], [1523]); make the agent name the real command or leave the line out.

**Verify:** each item names its own check; a ClaudeSkills PR per item group, merged after its tests pass.
