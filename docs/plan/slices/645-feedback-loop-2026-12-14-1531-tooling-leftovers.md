### Slice 645 — Feedback loop 2026-12-14-1531: night-start, resume and guard tooling leftovers

**Product:** Shared

*Status: planned (from the 2026-12-14-1531 feedback loop, `docs/plan/notes/2026-12-14-1531-feedback-loop.md`).*

All items are ClaudeSkills tooling (D:\ClaudeSkills, its own branch and PR). The driver half of item 1 (wait up to 180 s for a late `preflight.md`) shipped in the loop's ClaudeSkills PR.

## Work items

- [ ] 1. `skills/run-all-waves/start-detached.ps1` refuses to launch (or copies the newest `preflight.md` into the run folder) when a planned slice needs the phone and no `preflight.md` exists; and `skills/run-wave/all-waves-supervise.md` gets a restart line for a night stopped by a limit or pre-flight stop (ledger L1: the 2026-12-14-1531 night wrote `preflight.md` 21 s after the driver stopped, zero waves ran; same as ClaudeSkills Slice 110 item 7). Verify: a test that launches with a phone slice and no `preflight.md` gets a refusal.
- [ ] 2. Driver small review findings from the loop's PR (`D:\ClaudeSkills-worktrees\reviews\fl-1531-medium.md` 3-5): log once that the driver is waiting for `preflight.md`; carry `parked.md` and `supervisor-session.txt` when `preflight.md` arrives late; the stop message says the driver waited N s. From the check pass (`fl-1531-medium-2.md` 2-5): an empty half-written `preflight.md` is accepted; the wait sets no phase; the late-arrival test is timing-fragile and asserts only a negative. Verify: driver test asserts the log line and the message.
- [ ] 3. `live-checks` stops at its stop time, not early (ledger L2: the 1531 live-checks session shipped at 16:07 with about 555 lines untried and 14 minutes left). Verify: the brief or script reads the stop time and keeps taking lines until 5 minutes before it.
- [ ] 4. On a 429 or a dying driver, a wave commits and pushes each slice worktree's work to its draft PR and writes a resume note in the slice file (Slices 625 and 643b sat uncommitted in `s625` and `s643b` with only claim commits on #2034 and #2039). Verify: wave-step test with a dirty worktree and a limit stop.
- [ ] 5. `wave-step.mjs` `discardHalfCheckout` says "half checkout removed" when the folder stays; it must check and report the truth. Leftover folders `s638`, `s635-s635i2`, `s635-s635j` and `D:\ClaudeSkills-worktrees\tmp-out.txt` remain. Verify: unit test where removal fails prints "left".
- [ ] 6. `store-publish-guard.mjs` denies `reviewed-files.mjs` because `merge-gate.mjs:69` has an optional import inside try/catch, and reads `submit-app-store.yml` as naming no store (check ClaudeSkills PR #726 first; finish it instead if it fixes this). Verify: guard `--check` passes `node reviewed-files.mjs` and names the App Store for that workflow.
- [ ] 7. `home/rules/store-publishing.md` gets the Windows `store-submit-dino` exemption that today lives only in memory and RTST `.github/CLAUDE.md:40`. Verify: the rule file names it.
- [ ] 8. `agents/ship-branch.md:241-243` still reports billing blocks; the owner's rule (never ask to fix billing; ClaudeSkills merges on the local gate) lives only in memory. Move it into `home/CLAUDE.md` or `ship-branch.md`. Verify: grep finds it in the repo.
- [ ] 9. Watcher misuse: a watcher started with `&` and a misunderstood `--forget`. `watch-agents.mjs` refuses to run in a shell background job, and the run-wave watcher section explains `--forget`. Verify: test of the refusal.
- [ ] 10. `code-review-pass` leaves `REVIEWED_FILES_PLACEHOLDER` in review files (`cs116-medium-2.md`); the agent must fill or fail. Verify: `reviewed-files.mjs` rejects a file with the placeholder.
- [ ] 11. `wave-step merged` counts quoted `[ ]` inside code spans as open items. Verify: unit test.
- [ ] 12. Three `ledger --slice` tests fail on ClaudeSkills `main`. Verify: they pass.
- [ ] 13. A 5-hour limit in a night session tries the second account (`claude-b`) before stopping (memory "Hit the wall first"). Verify: driver test with a faked limit exit.
- [ ] 14. `checkin-line` refuses a question to the owner that a guard already answers (store guard `--check` sentence). Verify: test.

**Touches:** D:\ClaudeSkills `skills/run-all-waves/`, `skills/run-wave/`, `skills/feedback-loop/store-publish-guard.mjs`, `home/rules/store-publishing.md`, `agents/ship-branch.md`, `agents/code-review-pass.md`
