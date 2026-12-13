### Slice 639 — Dino: keep 99.0.0 test-build events out of production analytics
**Product:** Dino

*Planned 2026-12-13 (plan-cleanup, from the Slice 572 finding); not started.*

*Plan-cleanup check 2026-12-13: keep open. Worker ingest (`worker/events/dino.ts`, `batch.ts`) has no 99.0.0 filter (`git grep "99\.0\.0" origin/main -- worker` finds nothing), so items 1, 2 and 4 are open. Item 3 is partly done: `.claude/skills/summary-of-the-day/SKILL.md` line 27 already runs all queries with `version!=99.0.0 version!=1.0`; the analytics-query reader was not checked (global skill).*

**Why:** Slice 572 found rows with app version `99.0.0` in production `dino_usage`. 99.0.0 is the version the emulator and phone Debug builds are stamped with (`$script:EmulatorDinoDisplayVersion` in `tools/emulator/build-cache.ps1`, Slice 433/448) and the iOS simulator workflow (Slice 244). Test builds reach production analytics, against the rule that analytics count only real production users.

**Work:**
1. Read `dino_usage` (analytics-query) for `blob` app version `99.0.0`: count, platforms, dates, events.
2. Stop them at the source: the Worker ingest (`worker/events/dino.ts`, `worker/events/batch.ts`) drops events from a debug/test build, or the Debug builds send nothing (`production-only-analytics`). Test: a 99.0.0 event is not stored.
3. Make every reader of `dino_usage` (summary-of-the-day, analytics-query) exclude version 99.0.0 until old rows age out.
4. Verify live after the deploy: a stamped emulator build opens the app and no new 99.0.0 row appears.

**Touches:** `worker/events/dino.ts`, `worker/events/batch.ts`, `.claude/skills/summary-of-the-day/SKILL.md`, tests under `worker/`.
