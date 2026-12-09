# Slice 576 — Brief templates, gates and live-check tags (split out of Slice 538 items 6-9, 11, 12, 15-20, 28-30, 32-35, 39-42, 46-48, 86)
**Product:** Shared

*Planned 2026-12-09 by the plan cleanup (split out of Slice 538).*

**Touches:** ClaudeSkills `skills/run-wave/`, `skills/run-all-waves/`, `skills/feedback-loop/`, `home/`. Nothing in this repo's `src/`.

Build in ClaudeSkills. Each item keeps its text and Verify line from Slice 538 (`docs/plan/slices/538-feedback-loop-2026-12-07-2319-leftovers.md`).

1. [ ] Main-shell guard denial list in `all-waves-supervise.md` (item 6); run-checks and ship brief templates carry real paths and every required field (items 7, 8, 15, 17, 18, 19).
2. [ ] Wave ledger rotation under 100 KB (item 9; ledger was 303,485 bytes on 2026-12-09).
3. [ ] Findings files append-only guard (item 11); ship-branch board step on a card with no steps (item 12).
4. [ ] `wave-gate.mjs` gets a check-pass stage before shipping (item 28; not present on ClaudeSkills `81e61cd`).
5. [ ] `live-checks.mjs --lint` fails on an unknown tag (item 39; `TAGS` at `live-checks.mjs:15` unchanged); `[chrome]` local config and Worker deploy read (items 46, 47).
6. [ ] Skip-line quoting, Touches gaps in claims, push-branch reason, settings.json cut off, idle-pool watcher (items 29, 32, 33, 34, 35).
7. [ ] Coordinator context hand-off, `brief-plan-guard` false refusals, board done with open item, cloud placement id (items 40, 41, 42, 48); `-AsUTC` grep test (item 86); `run-all-waves.test.mjs` flake (item 20).

**Done when** each item is ticked with a test.
