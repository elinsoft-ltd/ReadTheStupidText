# Slice 576 — Brief templates, gates and live-check tags (split out of Slice 538 items 6-9, 11, 12, 15-20, 28-30, 32-35, 39-42, 46-48, 86)
**Product:** Shared

*Planned 2026-12-09 by the plan cleanup (split out of Slice 538).*

*Plan cleanup check 2026-12-10: stays open, nothing started (no PR, no claim). Checked live: `TAGS` at `skills/run-all-waves/live-checks.mjs:15` has no unknown-tag lint yet (item 5; note the file is under `run-all-waves`, not `run-wave`); no check-pass stage in `skills/run-wave/wave-gate.mjs` (item 4); ClaudeSkills PR #679 still OPEN (item 19); `agents/device-test.md` has no 60 s poll rule (item 13). Item 12 is already done: `tools-selftests.yml` `selftests` job has `timeout-minutes: 15` on origin/main. All other items are own work; none waits on an outside event.*

**Touches:** ClaudeSkills `skills/run-wave/`, `skills/run-all-waves/`, `skills/feedback-loop/`, `home/`. Nothing in this repo's `src/`.

Build in ClaudeSkills. Each item keeps its text and Verify line from Slice 538 (`docs/plan/slices/538-feedback-loop-2026-12-07-2319-leftovers.md`).

1. [ ] Main-shell guard denial list in `all-waves-supervise.md` (item 6); run-checks and ship brief templates carry real paths and every required field (items 7, 8, 15, 17, 18, 19).
2. [ ] Wave ledger rotation under 100 KB (item 9; ledger was 303,485 bytes on 2026-12-09).
3. [ ] Findings files append-only guard (item 11); ship-branch board step on a card with no steps (item 12).
4. [ ] `wave-gate.mjs` gets a check-pass stage before shipping (item 28; not present on ClaudeSkills `81e61cd`).
5. [ ] `live-checks.mjs --lint` fails on an unknown tag (item 39; `TAGS` at `live-checks.mjs:15` unchanged); `[chrome]` local config and Worker deploy read (items 46, 47).
6. [ ] Skip-line quoting, Touches gaps in claims, push-branch reason, settings.json cut off, idle-pool watcher (items 29, 32, 33, 34, 35).
7. [ ] Coordinator context hand-off, `brief-plan-guard` false refusals, board done with open item, cloud placement id (items 40, 41, 42, 48); `-AsUTC` grep test (item 86); `run-all-waves.test.mjs` flake (item 20).
8. [ ] The `plan.md` line "N of the unverified checks are tagged You" has no script: the index-pass agent hand-counted 147, then 24 (real 188, `[owner]` lines per section). Add it to `~/.claude/skills/run-wave/count-unverified.mjs --write`; briefs name that real path (a brief named a non-existent `tools/count-unverified.mjs`). Verify: --write sets the line, --check fails on a wrong number. (feedback loop 2026-12-09)
9. [ ] ship-branch PR bodies carried ticked placeholders before any run ("49,6xx", and a `--lint-docs: exit 0` check that does not exist; the coordinator invented it). Verify: merge-gate refuses a body with a ticked line holding `x` placeholders or naming a flag the script rejects. (feedback loop 2026-12-09)
10. [ ] Plan-cleanup: Slice 538 wrote new-slice body files outside the run folder, and `plan-cleanup/SKILL.md` steps 2 and 3 name different folders for the same files. Verify: one folder named in both steps. (feedback loop 2026-12-09)
11. [ ] `watch-agents.mjs --forget <id>` forgets and exits at once; the restart flow in the docs reads as if it keeps watching. Verify: docs say to start the watcher again after --forget, or --forget keeps watching. (feedback loop 2026-12-09)
12. [x] (done: `timeout-minutes: 15` on the `selftests` job, origin/main, checked 2026-12-10) `tools-selftests.yml` job `selftests (powershell)` was cancelled at its 10-minute cap (normal 4-9 min; run 48331850214); the iOS build job once failed with "not acquired by Runner". Verify: cap raised to 15 minutes (20 if still cut off). (feedback loop 2026-12-09)
13. [ ] A device-test agent's `gh run watch` polled too fast and hit the GitHub rate limit for about 10 minutes. Verify: `agents/device-test.md` says poll no faster than every 60 s. (feedback loop 2026-12-09)
14. [ ] Slice 406's session ticked review stage markers before the reviews ran. Verify: a marker is accepted only when its findings file exists. (feedback loop 2026-12-09)
15. [ ] The final local test run does not merge `origin/main` first: Slice 461 missed main's `AsyncGuardTests` until CI. Verify: run-checks merges origin/main into a scratch copy, or the brief says to. (feedback loop 2026-12-09)
16. [ ] `lint-flows.ps1` is not run by implement-slice and fix-review-findings when `.maestro/` changes, and shellcheck is not installed: Slice 561 lost about 40 minutes of CI to SC2046 and missing `screenshot-frames.json` rows. Verify: both agents run lint-flows on a `.maestro/` diff. (feedback loop 2026-12-09)
17. [ ] Sessions (housekeeping 3, the 553 and 415 coordinators) skipped `merge-gate.mjs --explain` at start although the prompt asks for it. Verify: wave-gate or the start step runs it. (feedback loop 2026-12-09)
18. [ ] Status answers to the owner gave clock times and finish times from memory: "23:05" was said at 22:33, ETAs slipped 21:30 to 00:10, and the owner had to ask "what is the status? its been 2 hours"; a brief also stated "Facts, checked live at 20:30" when it was 20:18. Fix: a status reply reads `date` first and gives an ETA only from measured step times; supervise mode volunteers status every 30 minutes. Verify: run-all-waves supervise doc and a hook/check that a reply naming a clock time follows a `date` call that turn. (feedback loop 2026-12-09)
19. [ ] secrets: the documented form `openssl rand -hex 32 | node append-secret.mjs <file> <KEY> ...` already works under the secrets guard; the coordinator did not try it first and built a guard change that two review passes showed bypassable, then dropped it (the owner's "yes" to change the hook is therefore not used). Two keys (SONOS_PROOF_KEY, ALEXA_MEDIA_KEY) were added at 20:15Z by another session (commit d74eefe) with no trace of which. ClaudeSkills PR #679 (Slice 515 check-pass fixes: `secrets.env|.` regex and `grep -r 'secrets.env' D:/secrets/` bypasses) is still open while Slice 515 is closed. Verify: #679 merged; manage-secrets names the `node -e` generator as denied and the pipe form as the way. (feedback loop 2026-12-09)

**Done when** each item is ticked with a test.
