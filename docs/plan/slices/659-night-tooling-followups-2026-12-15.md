### Slice 659 — Night 2026-12-15-1837 tooling follow-ups (ClaudeSkills code, found by the feedback loop)

**Product:** Shared

**Touches:** none in this repo; every item edits `D:\ClaudeSkills` (build each in a ClaudeSkills worktree and PR; this slice file only records them).

*Built 2026-12-15 in ClaudeSkills worktree `D:\ClaudeSkills-worktrees\s659` (branch `feat/s659`; PR number added by the coordinator); items 4 and 10 are only partly done (see below); not yet run live (see *Not yet verified*).*

**Work:**
- [x] 1. A live-checks session that still has todo lines must not end before its stop time: a Stop hook or a driver check (stop time is prompt text only today, `skills/run-all-waves/run-all-waves.ps1` near lines 1219 and 1240). The final session stopped at about 21:10 with 595 lines open and a 21:58 stop time; a debug build of the released commit counts as source-equal, yet "none were attempted" ([321], [322], [366]). Verify: a test session with open lines is refused a stop before the time.
- [x] 2. Reports and PR bodies say "N of M lines tried, the rest not tried because ...", never "no further reachable line was left" with lines open (PR #2079 said it; [322], [366]).
- [x] 3. `skills/run-wave/watch-agents.mjs` `primaryCheckout(cwd)` (about lines 999-1003) falls back to the cwd outside a repo and then makes `C:\Users\ashka-worktrees\watch` (EPERM, [99]). Refuse with a clear message or take `--repo`; add a test.
- [ ] 4. Housekeeping clears leftovers: worktree `lc-final` (PR #2079 merged), the empty held folder `plcu1900`, `scratch606` ([415], [641]-[644]).
  - Left (not ticked): `clean-stale.mjs --leftovers --dry-run` keeps `lc-final` (used within 1 h); `plcu1900` is an empty unlisted folder; `scratch606` is a non-git folder under the 24 h idle rule. Left for a housekeeping session after the idle windows pass (worktree removal needs git in housekeeping).
- [x] 5. Build Slice 106 item 18 (a brief naming a script that does not exist is refused: `.github/scripts/line-endings.mjs`, `run-wave/push-branch.mjs` were named wrongly, [498], [285]) and make `agents/run-checks.md` step 0a unconditional (a run-checks agent said hygiene "was not requested", [235], [246]).
- [x] 6. Build Slice 106 item 23(a): a CI workflow wait is a named route, so a denied `gh run view` is not handed to a subagent and a "wait for it to finish" brief does not dodge the 10-minute cap ([227], [233], [234], [251], [308]).
- [x] 7. `skills/plan-cleanup/SKILL.md` gets a brief template with a `Context:` line, so `plan-not-needed:` is never filled with numbers the brief does not name (6 hook round trips, [123]-[126], [574]-[608]).
- [x] 8. Slice 122's five small findings that sit only in `reviews/s122-fixes-medium.md` (phantom background id from tool_result text, a status outside the five known never clears an id, SendMessage re-wake not tracked, duplicated helpers, missing test cases) move into `docs/plan/small-findings.md` (ClaudeSkills; Slice 121 item 15 plans that backlog, now 69 open lines, not 51).
- [x] 9. Slice 122 item 4 ("only owner steps left" skip): the slice text says `[owner]` or `**You:**` anywhere on the item line, the code needs the tag right after the box; Slice 640's leftovers (items 18, 19) sat inside a larger unticked item, so 640 was probably not skipped. Align text and code, and add a test with Slice 640's real shape ([930], [1217], [1235]). Also correct the claim that all 11 small findings "fail to block rather than block wrongly": Slice 122 lines 54 (#7) and 56 (#9) are wrong blocks ([1221], [1239], [1451]).
- [ ] 10. (unticked 2026-12-16 by the feedback loop: the drift is still live, its own sub-note says "Left", `install.ps1` was never run; see Slice 654 item 45) The status-line drift (`~/.claude/settings.json` statusLine differs from `home/settings.json`) is not cleared by `install.ps1` (it ran and the drift stayed). Decide which wins, fix `docs/plan/unverified.md` line 1223 (the owner step cannot clear it) ([1225], [1243]).
  - Built: the repo `home/settings.json` wins; `install.ps1` now replaces `statusLine` whole (`install.test.mjs` passes; the installer itself was not run). Left (not ticked): fix `docs/plan/unverified.md` line 1223 in this repo (RTST) in the index pass.
- [x] 11. Plan and build must not share a worktree race: merge the plan PR before the build worktree gets the slice file (push-branch refused "COLLISION slice 122", [595]); add the rule to `run-wave` or make `push-branch.mjs` print the fix.
- [x] 12. The Stop hook that demands a clock read when a message quotes a time from an old log must skip a time quoted from a log, and a forced reply is not re-sent in full ([745], [758], [1444], [1451]).
- [x] 13. The `update-docs` agent says it ran a docs lint that does not exist (`question-stop.mjs --lint-docs`) and the PR body ticks it ([1403], [1523]); make the agent name the real command or leave the line out.

**Verify:** each item names its own check; a ClaudeSkills PR per item group, merged after its tests pass.

#### Built

Items 1, 2, 3, 5, 6, 7, 8, 9, 11, 12 and 13 are built in the ClaudeSkills worktree `D:\ClaudeSkills-worktrees\s659` (branch `feat/s659`). Items 4 and 10 are not ticked: see the notes under them.

#### Changed while building

- Item 1 is a driver check, not a Stop hook: `skills/run-all-waves/live-checks-continue.mjs` decides after each live-checks session whether to start another (open lines, minutes to the stop time, restart cap, no-progress guard); `skills/run-all-waves/run-all-waves.ps1` restarts the session with reason `final-moreN`.
- After review, the driver waits for the session's docs PR to merge before it counts open lines: up to `-LiveChecksMergeWaitSeconds` (default 900 after the medium2 review; it was 180).
- Code PR: ClaudeSkills PR #745 (https://github.com/ashkansirous/ClaudeSkills/pull/745), merged as 5940b30.
- Item 10: the repo `home/settings.json` wins; `install.ps1` replaces `statusLine` whole.

#### From review

- review read: `reviews/659-high.md` findings 11/11 "`LOG_QUOTE` exempts a whole line from the clock check when it holds any of `log(s)`, `output`"
- review read: `reviews/659-medium.md` findings 5/5 "LOG_QUOTE exemption still lets invented ETAs through"
- review read: `reviews/659-medium2.md` findings 5/5 "The new merge wait is a fixed 180 s"
- High pass: 5 important findings fixed (a continued session was not treated as the final one, `final-more`; no-progress guard off at restarts 0; fast failures restarted; `brief-plan-guard.mjs` script lookup; `LOG_QUOTE` breadth), plus small finding 11 (`--open` validation).
- Medium pass: 2 important findings fixed (`output` as a log word and `LOOKS_AHEAD`; the open count read before the docs PR merged, so the driver now waits up to `-LiveChecksMergeWaitSeconds`, default 180 at first, 900 after the next pass).
- review read: `reviews/659-check3.md` findings 3/3 "The helper call has no space"
- review read: `reviews/659-check4.md` findings 5/5 "waits the full 900 s"
- Medium2 pass (check of those fixes): important #1 "The new merge wait is a fixed 180 s" was FIXED, not skipped (the default wait is now 900 s). Small #2 (`Get-LiveChecksCount` returns -1 on a fetch or node failure) was also fixed. Small findings 3-5 not fixed (below).
- Check3 pass (last fix): important #1 "The helper call has no space" (`--open $open--now`) was FIXED, with a pwsh stub test that runs the call. Its small #2 (the merge wait is not capped by the stop time) and #3 (the recursion compares only with the previous session) have no recorded outcome here (not read in the code after the check).
- Check4 pass (final check on the merged code, ClaudeSkills PR #745, merged as 5940b30): Important findings 0. Small findings left open: a session that closes no line waits the full 900 s; a persistent -1 count is polled 900 s and not recorded in the state; the pwsh stub test fails unclearly without `pwsh`; the stub test finds the call by one line; a restart's stop time drifts later than the original `--stop`.
- Small, not fixed (speculative or outside this fix round):
  - Skipped #3 (`reviews/659-medium2.md`): "`isLogQuote` exempts a whole line" - small, outside this fix round, not fixed.
  - Skipped #4 (`reviews/659-medium2.md`): "`OPEN_WAIT` matches any" - small, outside the fix round (the finding says so), not fixed.
  - Skipped #5 (`reviews/659-medium2.md`): "`--forget` now fails outside a git repo" - small, outside the fix round (the finding says so), not fixed.
  - Skipped #6 (`reviews/659-high.md`): "`OPEN_WAIT` matches bare `until` followed within 40 characters" - small, speculative, not fixed.
  - Skipped #7 (`reviews/659-high.md`): "No test runs the new restart path in `Invoke-LiveChecks`" - small, outside this fix round, not fixed (see *Not yet verified*).
  - Skipped #8 (`reviews/659-high.md`): "`statusLine` is now replaced whole by the shared one on every install" - small, outside this fix round, not fixed.
  - High findings 9 and 10 are items 4 and 10 above, left open there.
  - Not recorded: the brief says nothing about the fate of small findings 3, 4 and 5 of `reviews/659-medium.md` ("MAKES_SCRIPT skips any line containing new/add/build/write/create", "Script discovery is forward-slash only", "The missing-script check runs for every Agent call"); they are neither claimed fixed nor skipped here.

#### For CLAUDE.md

None.

#### Not yet verified

- `install.sh` jq tests and `cloud/setup.test.mjs` were not run (Windows host, no CI).
- The live-checks restart loop of `run-all-waves.ps1` was never run in a real driver night; its tests are source checks and a pwsh argument stub.
- The `install.ps1` `statusLine` replace was not run (only `install.test.mjs` passes).
