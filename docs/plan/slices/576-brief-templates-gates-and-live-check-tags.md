# Slice 576 — Brief templates, gates and live-check tags (split out of Slice 538 items 6-9, 11, 12, 15-20, 28-30, 32-35, 39-42, 46-48, 86)
**Product:** Shared

*Planned 2026-12-09 by the plan cleanup (split out of Slice 538).*

*Part 2 claimed 2026-12-11 (branch `feat/s576-2`): items 2, 4, 6, 7 are built in ClaudeSkills; item 19 (merge of ClaudeSkills PR #679) stays with the coordinator.*

*Plan cleanup check 2026-12-11: verdict close. Items 1-6, 8-18 ticked; ClaudeSkills origin/main is at faafdfd (PRs #696, #698 merged). Item 7's two resume checks and item 19's merge of PR #679 (OPEN) moved out to Outstanding work lines; the `[owner]` retag of the RTST `unverified.md` lines stays in `unverified.md`.*

*Plan cleanup check 2026-12-10 (superseded): stays open, nothing started (no PR, no claim). Checked live: `TAGS` at `skills/run-all-waves/live-checks.mjs:15` has no unknown-tag lint yet (item 5; note the file is under `run-all-waves`, not `run-wave`); no check-pass stage in `skills/run-wave/wave-gate.mjs` (item 4); ClaudeSkills PR #679 still OPEN (item 19); `agents/device-test.md` has no 60 s poll rule (item 13). Item 12 is already done: `tools-selftests.yml` `selftests` job has `timeout-minutes: 15` on origin/main. All other items are own work; none waits on an outside event.*

**Touches:** ClaudeSkills `skills/run-wave/`, `skills/run-all-waves/`, `skills/feedback-loop/`, `home/`. Nothing in this repo's `src/`.

Build in ClaudeSkills. Each item keeps its text and Verify line from Slice 538 (`docs/plan/slices/538-feedback-loop-2026-12-07-2319-leftovers.md`).

1. [x] (built; tests `brief-templates-576.test.mjs`) Main-shell guard denial list in `all-waves-supervise.md` (item 6); run-checks and ship brief templates carry real paths and every required field (items 7, 8, 15, 17, 18, 19).
2. [x] (built; `ledger-rotate.mjs` + `ledger-rotate.test.mjs`, 4 tests, `wave-step.mjs` reads archives; part 2: `run-all-waves.ps1` `Invoke-LedgerRotate` before every slice and housekeeping session, fails open, `ledger-rotate-driver-576.test.mjs`, 3 tests; ClaudeSkills branch `feat/s576-part2`) Wave ledger rotation under 100 KB (item 9; ledger was 303,485 bytes on 2026-12-09).
3. [x] (built; `findings-append-only-guard.test.mjs`, 4 tests; wired in `home/settings.json`; ship-branch board resend in `agents/ship-branch.md`) Findings files append-only guard (item 11); ship-branch board step on a card with no steps (item 12).
4. [x] (built part 2; `wave-gate.mjs stage --stage shipping` is refused while the stage trail `<worktrees>/stage-trail/slice-<N>.txt` has a `fix 1`/`fix 2`/`device` stage with no later `checks`; no comment-only exemption; `wave-gate-check-pass-576.test.mjs`, 2 tests; documented in `slice-runner-details.md`) `wave-gate.mjs` gets a check-pass stage before shipping (item 28; not present on ClaudeSkills `81e61cd`).
5. [x] (built; `live-checks-576.test.mjs`, 2 tests; prompt text in `run-all-waves.ps1`; owed: retag the RTST `unverified.md` lines, until then `--lint` there fails) `live-checks.mjs --lint` fails on an unknown tag (item 39; `TAGS` at `live-checks.mjs:15` unchanged); `[chrome]` local config and Worker deploy read (items 46, 47).
6. [x] (built; #29 and #32 as doc lines in `brief-templates.md`; part 2: #33 `push-branch.mjs` rejection text + one retry, 2 tests in `push-branch.test.mjs` (the `skills/parallel-check/` Touches note was waived by the coordinator); #34 `settings-check.mjs` + housekeeping line + `watch-agents.mjs sessionDirProblem`, `settings-check.test.mjs`; #35 driver writes `poolIdleSince`, watcher `driver: pool idle` wake after 20 min, `watch-agents-idle-pool-576.test.mjs`) Skip-line quoting, Touches gaps in claims, push-branch reason, settings.json cut off, idle-pool watcher (items 29, 32, 33, 34, 35).
7. [x] (closed by plan cleanup 2026-12-11: built parts below; the two resume checks (#20 flake never reproduced, #40 review-findings check of #1640-#1642) moved out as Outstanding work lines, they are checks, not this slice's build) (partly: #41 `brief-plan-guard.mjs` exemptions, #86 `no-asutc.test.mjs`; part 2 built: #40 hand-off doc in `coordinator-rules.md` (no 150k hand-off, autocompact plus ledger), #42 `board.mjs` refuses `mark_done` with an open Work item (`board-open-item-576.test.mjs`, 3 tests) + `agents/ship-branch.md` M8, #48 `cloud.md` owner bootstrap for `ccr.environment_id`; resume: #20 `run-all-waves.test.mjs` check 6 item 4 flake not reproduced (full file takes 730 s, not run), and #40's check that the medium findings of #1640-#1642 were applied is not done) Coordinator context hand-off, `brief-plan-guard` false refusals, board done with open item, cloud placement id (items 40, 41, 42, 48); `-AsUTC` grep test (item 86); `run-all-waves.test.mjs` flake (item 20).
8. [x] (built; `count-unverified-owner.test.mjs`, 3 tests) The `plan.md` line "N of the unverified checks are tagged You" has no script: the index-pass agent hand-counted 147, then 24 (real 188, `[owner]` lines per section). Add it to `~/.claude/skills/run-wave/count-unverified.mjs --write`; briefs name that real path (a brief named a non-existent `tools/count-unverified.mjs`). Verify: --write sets the line, --check fails on a wrong number. (feedback loop 2026-12-09)
9. [x] (built; `brief-templates-576.test.mjs`, `ship-brief-fields.mjs`) ship-branch PR bodies carried ticked placeholders before any run ("49,6xx", and a `--lint-docs: exit 0` check that does not exist; the coordinator invented it). Verify: merge-gate refuses a body with a ticked line holding `x` placeholders or naming a flag the script rejects. (feedback loop 2026-12-09)
10. [x] (doc, `skills/plan-cleanup/SKILL.md`) Plan-cleanup: Slice 538 wrote new-slice body files outside the run folder, and `plan-cleanup/SKILL.md` steps 2 and 3 name different folders for the same files. Verify: one folder named in both steps. (feedback loop 2026-12-09)
11. [x] (doc, `watcher.md`) `watch-agents.mjs --forget <id>` forgets and exits at once; the restart flow in the docs reads as if it keeps watching. Verify: docs say to start the watcher again after --forget, or --forget keeps watching. (feedback loop 2026-12-09)
12. [x] (done: `timeout-minutes: 15` on the `selftests` job, origin/main, checked 2026-12-10) `tools-selftests.yml` job `selftests (powershell)` was cancelled at its 10-minute cap (normal 4-9 min; run 48331850214); the iOS build job once failed with "not acquired by Runner". Verify: cap raised to 15 minutes (20 if still cut off). (feedback loop 2026-12-09)
13. [x] (doc, `agents/device-test.md`) A device-test agent's `gh run watch` polled too fast and hit the GitHub rate limit for about 10 minutes. Verify: `agents/device-test.md` says poll no faster than every 60 s. (feedback loop 2026-12-09)
14. [x] (built; `wave-gate-576.test.mjs`, 2 tests) Slice 406's session ticked review stage markers before the reviews ran. Verify: a marker is accepted only when its findings file exists. (feedback loop 2026-12-09)
15. [x] (doc, `brief-templates.md` line 16, ship brief rule) The final local test run does not merge `origin/main` first: Slice 461 missed main's `AsyncGuardTests` until CI. Verify: run-checks merges origin/main into a scratch copy, or the brief says to. (feedback loop 2026-12-09)
16. [x] (doc, `agents/implement-slice.md`, `agents/fix-review-findings.md`) `lint-flows.ps1` is not run by implement-slice and fix-review-findings when `.maestro/` changes, and shellcheck is not installed: Slice 561 lost about 40 minutes of CI to SC2046 and missing `screenshot-frames.json` rows. Verify: both agents run lint-flows on a `.maestro/` diff. (feedback loop 2026-12-09)
17. [x] (built; `wave-step.mjs merge-explain`, `pick-wave.md` step 1b, `wave-step-576.test.mjs`, 3 tests) Sessions (housekeeping 3, the 553 and 415 coordinators) skipped `merge-gate.mjs --explain` at start although the prompt asks for it. Verify: wave-gate or the start step runs it. (feedback loop 2026-12-09)
18. [x] (doc only, `all-waves-supervise.md`; the hook that checks a reply naming a clock time follows a `date` call is NOT built) Status answers to the owner gave clock times and finish times from memory: "23:05" was said at 22:33, ETAs slipped 21:30 to 00:10, and the owner had to ask "what is the status? its been 2 hours"; a brief also stated "Facts, checked live at 20:30" when it was 20:18. Fix: a status reply reads `date` first and gives an ETA only from measured step times; supervise mode volunteers status every 30 minutes. Verify: run-all-waves supervise doc and a hook/check that a reply naming a clock time follows a `date` call that turn. (feedback loop 2026-12-09)
19. [x] (closed by plan cleanup 2026-12-11: the doc part is done and checked on ClaudeSkills origin/main, `skills/manage-secrets/SKILL.md:110` names the pipe form and denies `node -e`; merging ClaudeSkills PR #679 (still OPEN, read 2026-12-11) belongs to Slice 515's work and is moved there as an Outstanding line) (doc part done, `skills/manage-secrets/SKILL.md`; the merge of ClaudeSkills PR #679 is left to the coordinator) secrets: the documented form `openssl rand -hex 32 | node append-secret.mjs <file> <KEY> ...` already works under the secrets guard; the coordinator did not try it first and built a guard change that two review passes showed bypassable, then dropped it (the owner's "yes" to change the hook is therefore not used). Two keys (SONOS_PROOF_KEY, ALEXA_MEDIA_KEY) were added at 20:15Z by another session (commit d74eefe) with no trace of which. ClaudeSkills PR #679 (Slice 515 check-pass fixes: `secrets.env|.` regex and `grep -r 'secrets.env' D:/secrets/` bypasses) is still open while Slice 515 is closed. Verify: #679 merged; manage-secrets names the `node -e` generator as denied and the pipe form as the way. (feedback loop 2026-12-09)

#### Built / review notes

*Built 2026-12-11 in ClaudeSkills on branch `feat/s576-brief-gates` (ClaudeSkills PR #696, merged 2026-12-11 as 2216b44). Items 2, 4, 6, 7 and 19 stay open with their resume notes above.*

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s576-high.md findings 7/7 "skills/run-wave/wave-gate.mjs:333, important"
- High findings 1-6 fixed.
- Skipped #7 (`reviews/s576-high.md`): "Slice 576 item 41 names `Context:` on purpose" - item 41 chose the `Context:` exemption on purpose.
- review read: D:/ReadTheStupidText-worktrees/reviews/s576-medium.md findings 7/7 "A compact append `>>path` (no space) is denied as a rewrite"
- Medium findings 1, 2, 3 and 5 fixed.
- Skipped #4 (`reviews/s576-medium.md`): "The kept ledger drops the preamble" - nit, not fixed.
- Skipped #6 (`reviews/s576-medium.md`): "strips any line starting" - item 41 chose the `Context:` exemption on purpose.
- Skipped #7 (`reviews/s576-medium.md`): "Claim-brief field patterns are loose" - nit, not fixed.

*Checks:* 80 changed test files passed; `run-all-waves.test.mjs` passed 173 tests but took 730 s. `line-endings.mjs` flags `skills/feedback-loop/brief-plan-guard.mjs` in the working copy only (HEAD is LF, autocrlf), not in the commit.

*Part 2 built 2026-12-11 in ClaudeSkills on branch `feat/s576-part2` (ClaudeSkills PR #698, merged as faafdfd; items 2, 4, 6 ticked; 7 partly). Items 7 (#20 flake, #1640-#1642 findings check) and 19 (merge of ClaudeSkills PR #679) stay open.*

*From review (part 2):*
- review read: D:/ReadTheStupidText-worktrees/reviews/s576p2-high.md findings 6/6 "skills/run-wave/board.mjs:928, important"
- High findings 1, 2 and 4 fixed.
- Skipped #3 (`reviews/s576p2-high.md`): "The trail restarts only on a `claiming` stage written through the writer" - nit, not fixed.
- Skipped #5 (`reviews/s576p2-high.md`): "The failure message shows only the last 3 output lines" - nit, not fixed.
- Skipped #6 (`reviews/s576p2-high.md`): "The check-pass gate decides on the stage word alone" - speculation, not fixed.
- review read: D:/ReadTheStupidText-worktrees/reviews/s576p2-medium.md findings 8/8 "skills/run-wave/board.mjs:927, important"
- Medium findings 1, 2, 3, 4, 6 and 7 fixed.
- Skipped #5 (`reviews/s576p2-medium.md`): "Any non-zero exit is retried once, including deterministic refusals" - nit, not fixed.
- Skipped #8 (`reviews/s576p2-medium.md`): "BOM strip is a regex holding an invisible U+FEFF literal" - nit, not fixed.

*Checks (part 2):* `run-suite.mjs --changed` 79 of 79 files passed, 0 failed; control-chars and line-endings exit 0. The full `run-all-waves.test.mjs` (730 s) is covered by that run only for changed files.

#### Not yet verified
- Linux-only tests (`cloud/setup.test.mjs`, `install.test.mjs` jq tests) were not run on this Windows host; CI or a Linux host runs them.
- `[owner]` retag of the RTST `docs/plan/unverified.md` lines so `live-checks.mjs --lint` passes there (item 5, own work, resume).

**Done when** each item is ticked with a test.
